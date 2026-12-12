using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.VerifyVaultIntegrity;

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
        var existingVerifier = await _context.SystemSettings.FindAsync(["MasterKeyVerifier"], cancellationToken)
                               ?? throw new BusinessRuleException(
                                   DomainErrorCode.VaultMasterPasswordNotSet,
                                   "Kho tài liệu chưa thiết lập mật khẩu chính.");

        var saltSetting = await _context.SystemSettings.FindAsync(["MasterKeySalt"], cancellationToken)
                          ?? throw new BusinessRuleException(
                              DomainErrorCode.VaultIntegrityFailed,
                              "Thiếu dữ liệu Salt xác thực của Kho tài liệu.");

        var vaultRootSetting = await _context.SystemSettings.FindAsync(["VaultRootPath"], cancellationToken);
        var vaultRoot = vaultRootSetting?.Value is { Length: > 0 } configuredPath
            ? configuredPath
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault");

        var passwordBytes = Encoding.UTF8.GetBytes(request.Password);
        byte[]? key = null;

        try
        {
            key = _crypto.DeriveKey(passwordBytes, Convert.FromBase64String(saltSetting.Value));
            var verifierHex = _crypto.Sha256Hex(key);

            var expectedBytes = Encoding.UTF8.GetBytes(existingVerifier.Value.ToLowerInvariant());
            var actualBytes = Encoding.UTF8.GetBytes(verifierHex.ToLowerInvariant());
            if (expectedBytes.Length != actualBytes.Length
                || !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
            {
                throw new BusinessRuleException(
                    DomainErrorCode.VaultIntegrityFailed,
                    "Sai mật khẩu chính của Kho tài liệu.");
            }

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
                    var fullPath = Path.Combine(vaultRoot, document.VaultFilePath);
                    if (!File.Exists(fullPath))
                    {
                        result = new IntegrityResultDto(document.Id, document.Title, false, "Tệp vault bị thiếu trên ổ đĩa.");
                        results.Add(result);
                        continue;
                    }

                    var blob = await File.ReadAllBytesAsync(fullPath, cancellationToken);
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
                    result = new IntegrityResultDto(document.Id, document.Title, false, "Không giải mã được (sai khóa hoặc tệp hỏng).");
                }
                catch (IOException)
                {
                    result = new IntegrityResultDto(document.Id, document.Title, false, "Không đọc được tệp vault.");
                }

                results.Add(result);
            }

            return results;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            if (key is not null)
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }
    }
}