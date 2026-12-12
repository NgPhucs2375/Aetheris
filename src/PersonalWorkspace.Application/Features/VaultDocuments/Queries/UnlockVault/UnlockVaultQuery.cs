using System.Security.Cryptography;
using System.Text;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.UnlockVault;

public sealed record UnlockVaultQuery(string Password) : IRequest<UnlockVaultResultDto>;

public sealed class UnlockVaultQueryHandler : IRequestHandler<UnlockVaultQuery, UnlockVaultResultDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public UnlockVaultQueryHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<UnlockVaultResultDto> Handle(UnlockVaultQuery request, CancellationToken cancellationToken)
    {
        var existingVerifier = await _context.SystemSettings.FindAsync(["MasterKeyVerifier"], cancellationToken)
                               ?? throw new BusinessRuleException(
                                   DomainErrorCode.VaultMasterPasswordNotSet,
                                   "Kho tài liệu chưa thiết lập mật khẩu chính.");

        var saltSetting = await _context.SystemSettings.FindAsync(["MasterKeySalt"], cancellationToken)
                          ?? throw new BusinessRuleException(
                              DomainErrorCode.VaultIntegrityFailed,
                              "Thiếu dữ liệu Salt xác thực của Kho tài liệu.");

        var passwordBytes = Encoding.UTF8.GetBytes(request.Password);
        byte[]? key = null;
        string verifierHex;

        try
        {
            key = _crypto.DeriveKey(passwordBytes, Convert.FromBase64String(saltSetting.Value));
            verifierHex = _crypto.Sha256Hex(key);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            if (key is not null)
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        var expectedBytes = Encoding.UTF8.GetBytes(existingVerifier.Value.ToLowerInvariant());
        var actualBytes = Encoding.UTF8.GetBytes(verifierHex.ToLowerInvariant());
        if (expectedBytes.Length != actualBytes.Length
            || !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                "Sai mật khẩu chính của Kho tài liệu.");
        }

        return new UnlockVaultResultDto(true);
    }
}