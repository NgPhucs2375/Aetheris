using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.PreviewDocument;

public sealed record PreviewDocumentDto(string ContentType, string Base64, string FileName);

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
                       ?? throw new DomainException("Tài liệu không tồn tại.");

        if (document.OriginalSizeBytes > MaxPreviewBytes)
        {
            throw new DomainException("File quá lớn để xem trước — hãy dùng Giải mã & tải xuống.");
        }

        var saltBase64 = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "MasterKeySalt",
            () => Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)),
            cancellationToken);

        var vaultRoot = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "VaultRootPath",
            () => Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "PersonalVault"),
            cancellationToken);

        byte[] blob;
        try
        {
            blob = await File.ReadAllBytesAsync(
                Path.Combine(vaultRoot, document.VaultFilePath),
                cancellationToken);
        }
        catch (IOException)
        {
            throw new DomainException("File vault bị thiếu hoặc không đọc được.");
        }

        byte[] plain;
        try
        {
            var key = _crypto.DeriveKey(request.Password, Convert.FromBase64String(saltBase64));
            plain = _crypto.DecryptDecompress(blob, key);
        }
        catch (InvalidOperationException)
        {
            throw new DomainException("Sai mật khẩu chính hoặc file vault đã bị hỏng.");
        }

        var contentType = document.ContentType
                          ?? (MimeByExtension.TryGetValue(Path.GetExtension(document.OriginalFileName), out var mime)
                              ? mime
                              : "application/octet-stream");

        return new PreviewDocumentDto(contentType, Convert.ToBase64String(plain), document.OriginalFileName);
    }
}
