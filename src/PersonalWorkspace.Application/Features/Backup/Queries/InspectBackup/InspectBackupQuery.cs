using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Common.Models;

namespace PersonalWorkspace.Application.Backup.Queries.InspectBackup;

public sealed record InspectBackupQuery(string ZipFilePath) : IRequest<BackupManifestDto>;

public sealed class InspectBackupQueryHandler : IRequestHandler<InspectBackupQuery, BackupManifestDto>
{
    private readonly IBackupService _backup;

    public InspectBackupQueryHandler(IBackupService backup)
    {
        _backup = backup;
    }

    public Task<BackupManifestDto> Handle(InspectBackupQuery request, CancellationToken cancellationToken)
    {
        var manifest = _backup.InspectArchive(request.ZipFilePath);
        return Task.FromResult(manifest);
    }
}