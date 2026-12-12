using System.Security.Cryptography;
using System.Text;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.ExportDocument;

public sealed record ExportDocumentQuery(Guid Id, string Password) : IRequest<ExportedDocumentDto>;

public sealed class ExportDocumentQueryHandler
    : IRequestHandler<ExportDocumentQuery, ExportedDocumentDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public ExportDocumentQueryHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<ExportedDocumentDto> Handle(
        ExportDocumentQuery request,
        CancellationToken cancellationToken)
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
                "Checksum SHA-256 không khớp — tệp vault có thể đã bị can thiệp.");
        }

        return new ExportedDocumentDto(document.OriginalFileName, Convert.ToBase64String(plain));
    }
}