using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed record PurgeDocumentCommand(Guid Id) : IRequest<Unit>;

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
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Tài liệu không tồn tại.");

        var machine = new DocumentStateMachine(document.Status);
        machine.Purge();

        var vaultRoot = await WorkspaceSettings.GetVaultRootPathAsync(_context, cancellationToken);

        try
        {
            File.Delete(Path.Combine(vaultRoot, document.VaultFilePath));
        }
        catch (IOException)
        {
            // File vật lý có thể đã bị xóa trước đó; metadata vẫn chuyển sang Purged.
        }

        document.Status = machine.State;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}