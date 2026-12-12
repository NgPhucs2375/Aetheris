using System.Security.Cryptography;
using System.Text;
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ImportDocument;

public sealed record ImportDocumentCommand(
    string FileName,
    string ContentBase64,
    string Password,
    string? Title,
    string? Tags,
    string? Folder = null,
    string? ContentType = null,
    string? ExtractedText = null) : IRequest<Guid>;

public sealed class ImportDocumentCommandHandler : IRequestHandler<ImportDocumentCommand, Guid>
{
    private const long MaxFileSizeBytes = 50L * 1024 * 1024; // 50 MB

    // Danh sách các phần mở rộng tệp bị chặn để ngăn chặn việc lưu trữ các tệp thực thi nguy hiểm vào Kho tài liệu
    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".com", ".msi", ".msp", ".scr",
        ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta", ".cpl", ".reg"
    };

    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public ImportDocumentCommandHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<Guid> Handle(ImportDocumentCommand request, CancellationToken cancellationToken)
    {
        var safeFileName = Path.GetFileName(request.FileName);
        var extension = Path.GetExtension(safeFileName);

        if (!string.IsNullOrEmpty(extension) && BlockedExtensions.Contains(extension))
        {
            throw new BusinessRuleException(
                DomainErrorCode.ExecutableFileBlocked,
                $"Định dạng tệp '{extension}' thuộc nhóm thực thi nguy hiểm và bị chặn lưu vào Kho tài liệu.");
        }

        byte[] plain;
        try
        {
            plain = Convert.FromBase64String(request.ContentBase64);
        }
        catch (FormatException)
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                "Nội dung tệp Base64 không hợp lệ.");
        }

        if (plain.LongLength > MaxFileSizeBytes)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileSizeLimitExceeded,
                "Kích thước tệp vượt quá giới hạn tối đa 50 MB.");
        }

        // Biến : Các giá trị được sử dụng để lưu trữ và quản lý tệp trong Kho tài liệu
        var saltBase64 = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "MasterKeySalt",
            () => Convert.ToBase64String(RandomNumberGenerator.GetBytes(16)),
            cancellationToken);

        // Biến : Đường dẫn gốc của Kho tài liệu, nơi lưu trữ các tệp .vault    
        var vaultRoot = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "VaultRootPath",
            () => Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "PersonalVault"),
            cancellationToken);

        var passwordbyte = Encoding.UTF8.GetBytes(request.Password);
        var key = _crypto.DeriveKey(passwordbyte, Convert.FromBase64String(saltBase64));
        byte[] blob;
        string checksum;

        try
        {
            var verifierHex = _crypto.Sha256Hex(key);
            var existingVerifier = await _context.SystemSettings.FindAsync(["MasterKeyVerifier"], cancellationToken);
            if (existingVerifier is not null)
            {
                var expectedBytes = Encoding.UTF8.GetBytes(existingVerifier.Value.ToLowerInvariant());
                var actualBytes = Encoding.UTF8.GetBytes(verifierHex.ToLowerInvariant());
                if (expectedBytes.Length != actualBytes.Length
                    || !CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
                {
                    throw new BusinessRuleException(
                        DomainErrorCode.VaultIntegrityFailed,
                        "Sai mật khẩu chính của Kho tài liệu.");
                }
            }
            else
            {
                _context.SystemSettings.Add(new SystemSetting
                {
                    Key = "MasterKeyVerifier",
                    Value = verifierHex
                });
            }

            blob = _crypto.CompressEncrypt(plain, key);
            checksum = _crypto.Sha256Hex(plain);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        var id = Guid.NewGuid();
        var storedFileName = $"{id:N}.vault";
        var fullStoredPath = Path.Combine(vaultRoot, storedFileName);

        try
        {
            Directory.CreateDirectory(vaultRoot);
            await File.WriteAllBytesAsync(fullStoredPath, blob, cancellationToken);
        }
        catch (IOException exception)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                $"Không ghi được tệp vault: {exception.Message}");
        }

        try
        {
            var machine = new DocumentStateMachine(DocumentStatus.Draft);
            machine.Secure();

            var document = new VaultDocument
            {
                Id = id,
                Title = request.Title?.Trim() is { Length: > 0 } title
                    ? title
                    : Path.GetFileNameWithoutExtension(safeFileName),
                OriginalFileName = safeFileName,
                VaultFilePath = storedFileName,
                OriginalSizeBytes = plain.Length,
                EncryptedSizeBytes = blob.Length,
                ChecksumSha256 = checksum,
                Tags = request.Tags,
                Folder = request.Folder?.Trim() is { Length: > 0 } folder ? folder : null,
                ContentType = request.ContentType,
                ExtractedText = request.ExtractedText,
                Status = machine.State,
                CreatedAt = DateTime.UtcNow
            };

            _context.VaultDocuments.Add(document);
            await _context.SaveChangesAsync(cancellationToken);

            return id;
        }
        catch
        {
            try
            {
                if (File.Exists(fullStoredPath))
                {
                    File.Delete(fullStoredPath);
                }
            }
            catch (IOException)
            {
                // Bỏ qua lỗi dọn dẹp file tạm
            }

            throw;
        }
    }
}