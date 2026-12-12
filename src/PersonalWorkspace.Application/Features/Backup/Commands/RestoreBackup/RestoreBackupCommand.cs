using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.Backup.Commands.RestoreBackup;

public sealed record RestoreBackupCommand(string ZipFilePath) : IRequest;

public sealed class RestoreBackupCommandHandler : IRequestHandler<RestoreBackupCommand>
{
    private readonly IApplicationDbContext _context;
    private readonly IBackupService _backup;

    public RestoreBackupCommandHandler(IApplicationDbContext context, IBackupService backup)
    {
        _context = context;
        _backup = backup;
    }

    public async Task Handle(RestoreBackupCommand request, CancellationToken cancellationToken)
    {
        var vaultRoot = await WorkspaceSettings.GetOrDefaultAsync(
            _context,
            "VaultRootPath",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault"),
            cancellationToken);

        await _backup.RestoreSnapshotAsync(request.ZipFilePath, vaultRoot, cancellationToken);
    }
}