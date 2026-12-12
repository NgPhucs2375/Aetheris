// DeleteLedgerTemplateCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.DeleteLedgerTemplate;

public sealed record DeleteLedgerTemplateCommand(Guid Id) : IRequest<Unit>;

public sealed class DeleteLedgerTemplateCommandHandler : IRequestHandler<DeleteLedgerTemplateCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteLedgerTemplateCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteLedgerTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _context.LedgerTemplates.FindAsync([request.Id], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Mẫu sổ cái không tồn tại.");

        _context.LedgerTemplates.Remove(template);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}