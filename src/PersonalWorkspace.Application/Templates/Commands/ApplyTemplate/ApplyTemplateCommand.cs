using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.ApplyTemplate;

public sealed record ApplyTemplateCommand(Guid Id) : IRequest<CreateTransactionResult>;

public sealed class ApplyTemplateCommandHandler : IRequestHandler<ApplyTemplateCommand, CreateTransactionResult>
{
    private readonly IApplicationDbContext _context;
    private readonly IMediator _mediator;

    public ApplyTemplateCommandHandler(IApplicationDbContext context, IMediator mediator)
    {
        _context = context;
        _mediator = mediator;
    }

    public async Task<CreateTransactionResult> Handle(ApplyTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _context.LedgerTemplates.FindAsync([request.Id], cancellationToken)
                       ?? throw new DomainException("Mẫu không tồn tại.");

        var now = DateTime.Now;
        var day = Math.Min(template.DayOfMonth, DateTime.DaysInMonth(now.Year, now.Month));

        return await _mediator.Send(new CreateTransactionCommand(
            template.WalletId,
            template.CategoryId,
            template.Amount,
            template.Type,
            new DateTime(now.Year, now.Month, day, now.Hour, now.Minute, 0),
            template.Note), cancellationToken);
    }
}
