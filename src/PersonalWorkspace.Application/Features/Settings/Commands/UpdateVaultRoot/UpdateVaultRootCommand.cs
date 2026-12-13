// UpdateVaultRootCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateVaultRoot;

public sealed record UpdateVaultRootCommand(string Path, bool MigrateExisting = true)
    : IRequest<VaultRootUpdateResult>;

public sealed class UpdateVaultRootCommandHandler
    : IRequestHandler<UpdateVaultRootCommand, VaultRootUpdateResult>
{
    private const string VaultRootKey = "VaultRootPath";

    private readonly IApplicationDbContext _context;

    public UpdateVaultRootCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<VaultRootUpdateResult> Handle(
        UpdateVaultRootCommand request,
        CancellationToken cancellationToken)
    {
        var raw = request.Path.Trim();
        if (!Path.IsPathFullyQualified(raw))
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                "Đường dẫn phải tuyệt đối, ví dụ D:\\AetherisVault.");
        }

        string newRoot;
        try
        {
            newRoot = Path.GetFullPath(raw);
        }
        catch (Exception exception)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                $"Đường dẫn không hợp lệ: {exception.Message}");
        }

        var oldRoot = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            VaultRootKey,
            () => Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "PersonalVault"),
            cancellationToken);

        if (string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(oldRoot)),
                Path.TrimEndingDirectorySeparator(newRoot),
                StringComparison.OrdinalIgnoreCase))
        {
            return new VaultRootUpdateResult(newRoot, 0);
        }

        try
        {
            Directory.CreateDirectory(newRoot);
        }
        catch (Exception exception)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                $"Không tạo được thư mục {newRoot}: {exception.Message}");
        }

        var probePath = Path.Combine(newRoot, $".write-test-{Guid.NewGuid():N}");
        try
        {
            await File.WriteAllTextAsync(probePath, "ok", cancellationToken);
            File.Delete(probePath);
        }
        catch (Exception exception)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                $"Thư mục {newRoot} không ghi được: {exception.Message}");
        }

        var migrated = 0;
        if (request.MigrateExisting && Directory.Exists(oldRoot))
        {
            foreach (var sourceFile in Directory.EnumerateFiles(oldRoot, "*.vault"))
            {
                var destination = Path.Combine(newRoot, Path.GetFileName(sourceFile));
                try
                {
                    File.Copy(sourceFile, destination, overwrite: true);
                    migrated++;
                }
                catch (Exception exception)
                {
                    throw new BusinessRuleException(
                        DomainErrorCode.FileStorageError,
                        $"Không chuyển được {Path.GetFileName(sourceFile)}: {exception.Message}");
                }
            }
        }

        await SaveRootAsync(newRoot, cancellationToken);

        if (migrated > 0)
        {
            foreach (var sourceFile in Directory.EnumerateFiles(oldRoot, "*.vault"))
            {
                try
                {
                    File.Delete(sourceFile);
                }
                catch (IOException)
                {
                    // File đang mở (preview) — giữ bản cũ, không chặn đổi thư mục.
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        return new VaultRootUpdateResult(newRoot, migrated);
    }

    private async Task SaveRootAsync(string value, CancellationToken cancellationToken)
    {
        var setting = await _context.SystemSettings.FindAsync([VaultRootKey], cancellationToken);
        if (setting is null)
        {
            _context.SystemSettings.Add(new SystemSetting { Key = VaultRootKey, Value = value });
        }
        else
        {
            setting.Value = value;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}