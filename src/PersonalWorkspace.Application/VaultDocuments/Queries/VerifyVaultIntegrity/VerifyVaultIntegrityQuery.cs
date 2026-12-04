using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.VerifyVaultIntegrity;

public sealed record IntegrityResultDto(Guid Id, string Title, bool Ok, string? Message);

public sealed record VerifyVaultIntegrityQuery(string Password) : IRequest<IReadOnlyList<IntegrityResultDto>>;

public sealed class VerifyVaultIntegrityQueryHandler
    : IRequestHandler<VerifyVaultIntegrityQuery, IReadOnlyList<IntegrityResultDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public VerifyVaultIntegrityQueryHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<IReadOnlyList<IntegrityResultDto>> Handle(
        VerifyVaultIntegrityQuery request,
        CancellationToken cancellationToken)
    {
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

        var key = _crypto.DeriveKey(request.Password, Convert.FromBase64String(saltBase64));

        var documents = await _context.VaultDocuments
            .AsNoTracking()
            .Where(document => document.Status != DocumentStatus.Purged)
            .ToListAsync(cancellationToken);

        var results = new List<IntegrityResultDto>(documents.Count);
        foreach (var document in documents)
        {
            IntegrityResultDto result;
            try
            {
                var blob = await File.ReadAllBytesAsync(
                    Path.Combine(vaultRoot, document.VaultFilePath),
                    cancellationToken);

                var plain = _crypto.DecryptDecompress(blob, key);
                var actual = _crypto.Sha256Hex(plain);
                var ok = string.Equals(actual, document.ChecksumSha256, StringComparison.OrdinalIgnoreCase);
                result = new IntegrityResultDto(
                    document.Id,
                    document.Title,
                    ok,
                    ok ? null : "Checksum SHA-256 không khớp.");
            }
            catch (InvalidOperationException)
            {
                result = new IntegrityResultDto(document.Id, document.Title, false, "Không giải mã được (sai khóa hoặc file hỏng).");
            }
            catch (IOException)
            {
                result = new IntegrityResultDto(document.Id, document.Title, false, "File vault bị thiếu.");
            }

            results.Add(result);
        }

        return results;
    }
}
