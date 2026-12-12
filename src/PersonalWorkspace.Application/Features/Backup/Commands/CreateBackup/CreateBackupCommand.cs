using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.Backup.Commands.CreateBackup;

public sealed record CreateBackupCommand : IRequest<string>;

public sealed class CreateBackupCommandHandler : IRequestHandler<CreateBackupCommand, string>
{
    private readonly IApplicationDbContext _context;
    private readonly IBackupService _backup;

    public CreateBackupCommandHandler(IApplicationDbContext context, IBackupService backup)
    {
        _context = context;
        _backup = backup;
    }

    public async Task<string> Handle(CreateBackupCommand request, CancellationToken cancellationToken)
    {
       var vaultRoot = await WorkspaceSettings.GetVaultRootPathAsync(_context, cancellationToken);
        return await Task.Run(() => _backup.CreateSnapshot(vaultRoot), cancellationToken);
    }
}
