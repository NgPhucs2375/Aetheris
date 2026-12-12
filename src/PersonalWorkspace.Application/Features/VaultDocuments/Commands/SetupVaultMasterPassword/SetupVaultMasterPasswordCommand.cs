using System.Security.Cryptography;
using System.Text;
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.SetupVaultMasterPassword;

public sealed record SetupVaultMasterPasswordCommand(string Password) : IRequest<Unit>;

public sealed class SetupVaultMasterPasswordCommandHandler : IRequestHandler<SetupVaultMasterPasswordCommand, Unit>
{
    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public SetupVaultMasterPasswordCommandHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<Unit> Handle(SetupVaultMasterPasswordCommand request, CancellationToken cancellationToken)
    {
        var existingVerifier = await _context.SystemSettings.FindAsync(["MasterKeyVerifier"], cancellationToken);
        if (existingVerifier is not null)
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultMasterPasswordAlreadySet,
                "Kho tài liệu đã được thiết lập mật khẩu chính. Hãy dùng chức năng đổi mật khẩu.");
        }

        var saltBase64 = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "MasterKeySalt",
            () => Convert.ToBase64String(RandomNumberGenerator.GetBytes(16)),
            cancellationToken);

        var passwordBytes = Encoding.UTF8.GetBytes(request.Password);
        byte[]? key = null;
        string verifierHex;

        try
        {
            key = _crypto.DeriveKey(passwordBytes, Convert.FromBase64String(saltBase64));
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

        _context.SystemSettings.Add(new SystemSetting
        {
            Key = "MasterKeyVerifier",
            Value = verifierHex
        });

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}