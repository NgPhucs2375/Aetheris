using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Transactions.Queries.GetUpcomingRecurring;

public sealed record RecurringReminderDto(
    Guid TransactionId,
    string CategoryName,
    string? CategoryColorHex,
    string WalletName,
    decimal Amount,
    TransactionType Type,
    DateTime DueDate,
    string? Note);

public sealed record GetUpcomingRecurringQuery(int Days) : IRequest<IReadOnlyList<RecurringReminderDto>>;

public sealed class GetUpcomingRecurringQueryHandler
    : IRequestHandler<GetUpcomingRecurringQuery, IReadOnlyList<RecurringReminderDto>>
{
    private readonly IApplicationDbContext _context;

    public GetUpcomingRecurringQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<RecurringReminderDto>> Handle(
        GetUpcomingRecurringQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var horizon = now.AddDays(Math.Clamp(request.Days, 1, 60));

        var recurring = await _context.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Wallet)
            .Include(transaction => transaction.Category)
            .Where(transaction => transaction.IsRecurring
                                  && transaction.NextDueDate != null)
            .ToListAsync(cancellationToken);

        var reminders = new List<RecurringReminderDto>();
        foreach (var transaction in recurring)
        {
            var due = transaction.NextDueDate!.Value;
            var guard = 0;

            while (due <= horizon && guard++ < 366)
            {
                reminders.Add(new RecurringReminderDto(
                    transaction.Id,
                    transaction.Category!.Name,
                    transaction.Category!.ColorHex,
                    transaction.Wallet!.Name,
                    transaction.Amount,
                    transaction.Type,
                    due,
                    transaction.Note));

                due = CreateTransactionCommandHandler.Advance(
                    due,
                    transaction.RecurrenceUnit!,
                    transaction.RecurrenceInterval ?? 1);
            }
        }

        return reminders
            .OrderBy(reminder => reminder.DueDate)
            .ToList();
    }
}
