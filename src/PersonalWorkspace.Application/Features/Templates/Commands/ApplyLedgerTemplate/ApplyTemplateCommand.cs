using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.ApplyLedgerTemplate;

public sealed record ApplyTemplateCommand(
    Guid Id,
    int? Year = null,
    int? Month = null,
    decimal? OverrideAmount = null) : IRequest<CreateTransactionResultDto>;

public sealed class ApplyTemplateCommandHandler : IRequestHandler<ApplyTemplateCommand, CreateTransactionResultDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IMediator _mediator;

    public ApplyTemplateCommandHandler(IApplicationDbContext context, IMediator mediator)
    {
        _context = context;
        _mediator = mediator;
    }

    public async Task<CreateTransactionResultDto> Handle(ApplyTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _context.LedgerTemplates.FindAsync([request.Id], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Mẫu sổ cái không tồn tại.");

        var now = DateTime.Now;
        var targetYear = request.Year ?? now.Year;
        var targetMonth = request.Month ?? now.Month;
        var day = Math.Min(template.DayOfMonth, DateTime.DaysInMonth(targetYear, targetMonth));
        var transactionDate = new DateTime(targetYear, targetMonth, day, now.Hour, now.Minute, 0);

        return await _mediator.Send(new CreateTransactionCommand(
            template.WalletId,
            template.CategoryId,
            request.OverrideAmount ?? template.Amount,
            template.Type,
            transactionDate,
            string.IsNullOrWhiteSpace(template.Note) ? template.Name : template.Note), cancellationToken);
    }
}