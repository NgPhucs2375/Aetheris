using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ChangeVaultMasterPassword;

public sealed record ChangeVaultMasterPasswordCommand(string CurrentPassword, string NewPassword) : IRequest<int>;

public sealed class ChangeVaultMasterPasswordCommandHandler : IRequestHandler<ChangeVaultMasterPasswordCommand, int>
{
    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public ChangeVaultMasterPasswordCommandHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<int> Handle(ChangeVaultMasterPasswordCommand request, CancellationToken cancellationToken)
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
        var vaultRoot = vaultRootSetting?.Value is { Length: > 0 } configuredRoot
            ? configuredRoot
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault");

        var currentPasswordBytes = Encoding.UTF8.GetBytes(request.CurrentPassword);
        var newPasswordBytes = Encoding.UTF8.GetBytes(request.NewPassword);
        byte[]? oldKey = null;
        byte[]? newKey = null;

        var sessionId = Guid.NewGuid().ToString("N");
        var stagedFiles = new List<(Domain.Entities.VaultDocument Document, string TargetPath, string TempPath, string BackupPath, long NewSize)>();
        var swappedFiles = new List<(string TargetPath, string BackupPath)>();

        try
        {
            oldKey = _crypto.DeriveKey(currentPasswordBytes, Convert.FromBase64String(saltSetting.Value));
            var oldVerifierHex = _crypto.Sha256Hex(oldKey);

            var expectedBytes = Encoding.UTF8.GetBytes(existingVerifier.Value.ToLowerInvariant());
            var actualBytes = Encoding.UTF8.GetBytes(oldVerifierHex.ToLowerInvariant());
            if (expectedBytes.Length != actualBytes.Length
                || !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
            {
                throw new BusinessRuleException(
                    DomainErrorCode.VaultIntegrityFailed,
                    "Mật khẩu chính hiện tại không đúng.");
            }

            var newSalt = RandomNumberGenerator.GetBytes(16);
            var newSaltBase64 = Convert.ToBase64String(newSalt);
            newKey = _crypto.DeriveKey(newPasswordBytes, newSalt);
            var newVerifierHex = _crypto.Sha256Hex(newKey);

            var activeDocuments = await _context.VaultDocuments
                .Where(doc => doc.Status != DocumentStatus.Purged)
                .ToListAsync(cancellationToken);

            foreach (var doc in activeDocuments)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var fullPath = Path.Combine(vaultRoot, doc.VaultFilePath);
                if (!File.Exists(fullPath))
                {
                    throw new BusinessRuleException(
                        DomainErrorCode.FileStorageError,
                        $"Không tìm thấy tệp mã hóa '{doc.OriginalFileName}' để mã hóa lại.");
                }

                var oldBlob = await File.ReadAllBytesAsync(fullPath, cancellationToken);
                var plain = _crypto.DecryptDecompress(oldBlob, oldKey);
                byte[] newBlob;
                try
                {
                    newBlob = _crypto.CompressEncrypt(plain, newKey);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(plain);
                }

                var tempPath = $"{fullPath}.rekey.{sessionId}.tmp";
                var backupPath = $"{fullPath}.rekey.{sessionId}.bak";
                await File.WriteAllBytesAsync(tempPath, newBlob, cancellationToken);
                stagedFiles.Add((doc, fullPath, tempPath, backupPath, newBlob.Length));
            }

            // Hoán đổi file nguyên tử từng phần với bản dự phòng .bak để có thể rollback nếu lỗi IO/DB.
            foreach (var item in stagedFiles)
            {
                File.Move(item.TargetPath, item.BackupPath, overwrite: true);
                swappedFiles.Add((item.TargetPath, item.BackupPath));
                File.Move(item.TempPath, item.TargetPath, overwrite: true);
                item.Document.EncryptedSizeBytes = item.NewSize;
            }

            saltSetting.Value = newSaltBase64;
            existingVerifier.Value = newVerifierHex;
            await _context.SaveChangesAsync(cancellationToken);

            foreach (var (_, backupPath) in swappedFiles)
            {
                TryDeleteFile(backupPath);
            }

            return stagedFiles.Count;
        }
        catch
        {
            foreach (var (targetPath, backupPath) in swappedFiles)
            {
                try
                {
                    if (File.Exists(backupPath))
                    {
                        File.Move(backupPath, targetPath, overwrite: true);
                    }
                }
                catch
                {
                    // Giữ bản .bak nếu rollback tự động gặp lỗi.
                }
            }

            foreach (var item in stagedFiles)
            {
                TryDeleteFile(item.TempPath);
            }

            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(currentPasswordBytes);
            CryptographicOperations.ZeroMemory(newPasswordBytes);
            if (oldKey is not null)
            {
                CryptographicOperations.ZeroMemory(oldKey);
            }
            if (newKey is not null)
            {
                CryptographicOperations.ZeroMemory(newKey);
            }
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Bỏ qua lỗi dọn dẹp file tạm.
        }
    }
}
