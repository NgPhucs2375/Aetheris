using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed class UpdateDocumentCommandHandler : IRequestHandler<UpdateDocumentCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateDocumentCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _context.VaultDocuments.FindAsync([request.Id], cancellationToken)
                       ?? throw new DomainException("Tài liệu không tồn tại.");

        document.Title = request.Title.Trim();
        document.Tags = request.Tags;
        document.Folder = request.Folder?.Trim() is { Length: > 0 } folder ? folder : null;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

public sealed class ArchiveDocumentCommandHandler : IRequestHandler<ArchiveDocumentCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public ArchiveDocumentCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(ArchiveDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _context.VaultDocuments.FindAsync([request.Id], cancellationToken)
                       ?? throw new DomainException("Tài liệu không tồn tại.");

        var machine = new DocumentStateMachine(document.Status);
        machine.Archive();

        document.Status = machine.State;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

public sealed class PurgeDocumentCommandHandler : IRequestHandler<PurgeDocumentCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public PurgeDocumentCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(PurgeDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _context.VaultDocuments.FindAsync([request.Id], cancellationToken)
                       ?? throw new DomainException("Tài liệu không tồn tại.");

        var machine = new DocumentStateMachine(document.Status);
        machine.Purge();

        var vaultRoot = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "VaultRootPath",
            () => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault"),
            cancellationToken);

        try
        {
            File.Delete(Path.Combine(vaultRoot, document.VaultFilePath));
        }
        catch (IOException)
        {
            // File may already be gone; the metadata still moves to Purged.
        }

        document.Status = machine.State;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
