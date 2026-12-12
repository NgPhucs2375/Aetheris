using System.Security.Cryptography;
using System.Text;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.PreviewDocument;

public sealed record PreviewDocumentQuery(Guid Id, string Password) : IRequest<PreviewDocumentDto>;

public sealed class PreviewDocumentQueryHandler : IRequestHandler<PreviewDocumentQuery, PreviewDocumentDto>
{
    private const long MaxPreviewBytes = 30L * 1024 * 1024;

    private static readonly Dictionary<string, string> MimeByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml",
        [".txt"] = "text/plain",
        [".md"] = "text/plain",
        [".csv"] = "text/plain",
        [".json"] = "text/plain",
        [".log"] = "text/plain",
        [".xml"] = "text/plain",
        [".html"] = "text/html",
        [".cs"] = "text/plain",
        [".ts"] = "text/plain",
        [".js"] = "text/plain",
        [".py"] = "text/plain",
        [".rs"] = "text/plain",
        [".java"] = "text/plain",
        [".c"] = "text/plain",
        [".cpp"] = "text/plain",
        [".go"] = "text/plain",
        [".sql"] = "text/plain",
        [".sh"] = "text/plain",
        [".yml"] = "text/plain",
        [".yaml"] = "text/plain",
        [".toml"] = "text/plain"
    };

    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public PreviewDocumentQueryHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<PreviewDocumentDto> Handle(PreviewDocumentQuery request, CancellationToken cancellationToken)
    {
        var document = await _context.VaultDocuments.FindAsync([request.Id], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Tài liệu không tồn tại.");

        if (document.Status == DocumentStatus.Purged)
        {
            throw new BusinessRuleException(
                DomainErrorCode.DocumentPurged,
                "Tài liệu đã bị tiêu hủy vĩnh viễn.");
        }

        if (document.OriginalSizeBytes > MaxPreviewBytes)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileSizeLimitExceeded,
                "Tệp quá lớn để xem trước (tối đa 30 MB) — hãy dùng Giải mã & tải xuống.");
        }

        var saltSetting = await _context.SystemSettings.FindAsync(["MasterKeySalt"], cancellationToken)
                          ?? throw new BusinessRuleException(
                              DomainErrorCode.VaultMasterPasswordNotSet,
                              "Kho tài liệu chưa được khởi tạo.");

        var vaultRootSetting = await _context.SystemSettings.FindAsync(["VaultRootPath"], cancellationToken);
        var vaultRoot = vaultRootSetting?.Value is { Length: > 0 } configuredPath
            ? configuredPath
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault");

        var fullPath = Path.Combine(vaultRoot, document.VaultFilePath);
        if (!File.Exists(fullPath))
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultFileMissing,
                "Tệp vật lý trong Kho tài liệu bị thiếu.");
        }

        byte[] blob;
        try
        {
            blob = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        }
        catch (IOException exception)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                $"Không đọc được tệp vault: {exception.Message}");
        }

        var passwordBytes = Encoding.UTF8.GetBytes(request.Password);
        byte[]? key = null;
        byte[] plain;

        try
        {
            key = _crypto.DeriveKey(passwordBytes, Convert.FromBase64String(saltSetting.Value));
            plain = _crypto.DecryptDecompress(blob, key);
        }
        catch (InvalidOperationException)
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                "Sai mật khẩu chính hoặc tệp vault đã bị hỏng.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            if (key is not null)
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        if (!string.IsNullOrEmpty(document.ChecksumSha256)
            && !string.Equals(_crypto.Sha256Hex(plain), document.ChecksumSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                "Tệp vault không khớp checksum SHA-256 (có thể đã bị hỏng).");
        }

        var contentType = document.ContentType
                          ?? (MimeByExtension.TryGetValue(Path.GetExtension(document.OriginalFileName), out var mime)
                              ? mime
                              : "application/octet-stream");

        return new PreviewDocumentDto(contentType, Convert.ToBase64String(plain), document.OriginalFileName);
    }
}