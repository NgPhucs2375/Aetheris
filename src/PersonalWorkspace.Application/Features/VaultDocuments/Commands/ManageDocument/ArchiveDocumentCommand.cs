using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed record ArchiveDocumentCommand(Guid Id) : IRequest<Unit>;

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
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Tài liệu không tồn tại.");

        var machine = new DocumentStateMachine(document.Status);
        machine.Archive();

        document.Status = machine.State;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}