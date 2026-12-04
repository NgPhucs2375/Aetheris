using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.DeleteTemplate;

public sealed record DeleteTemplateCommand(Guid Id) : IRequest<Unit>;

public sealed class DeleteTemplateCommandHandler : IRequestHandler<DeleteTemplateCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteTemplateCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _context.LedgerTemplates.FindAsync([request.Id], cancellationToken)
                       ?? throw new DomainException("Mẫu không tồn tại.");

        _context.LedgerTemplates.Remove(template);
        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
