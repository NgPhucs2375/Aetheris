using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.ExportDocument;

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
                       ?? throw new DomainException("Tài liệu không tồn tại.");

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

        if (!string.Equals(_crypto.Sha256Hex(plain), document.ChecksumSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Checksum SHA-256 không khớp — file vault có thể đã bị can thiệp.");
        }

        return new ExportedDocumentDto(document.OriginalFileName, Convert.ToBase64String(plain));
    }
}
