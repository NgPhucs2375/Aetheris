using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.UnlockVault;

public sealed record UnlockVaultResult(bool Setup, bool Ok);

public sealed record UnlockVaultQuery(string Password) : IRequest<UnlockVaultResult>;

public sealed class UnlockVaultQueryHandler : IRequestHandler<UnlockVaultQuery, UnlockVaultResult>
{
    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public UnlockVaultQueryHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<UnlockVaultResult> Handle(UnlockVaultQuery request, CancellationToken cancellationToken)
    {
        var saltBase64 = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "MasterKeySalt",
            () => Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)),
            cancellationToken);

        var key = _crypto.DeriveKey(request.Password, Convert.FromBase64String(saltBase64));
        var verifierHex = _crypto.Sha256Hex(key);

        var existing = await _context.SystemSettings.FindAsync(["MasterKeyVerifier"], cancellationToken);
        if (existing is null)
        {
            _context.SystemSettings.Add(new SystemSetting
            {
                Key = "MasterKeyVerifier",
                Value = verifierHex
            });
            await _context.SaveChangesAsync(cancellationToken);
            return new UnlockVaultResult(true, true);
        }

        if (!string.Equals(existing.Value, verifierHex, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Sai mật khẩu chính.");
        }

        return new UnlockVaultResult(false, true);
    }
}
