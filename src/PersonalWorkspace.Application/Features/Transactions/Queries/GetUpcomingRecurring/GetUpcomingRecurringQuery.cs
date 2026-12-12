// GetUpcomingRecurringQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Transactions.Queries.GetUpcomingRecurring;

public sealed record GetUpcomingRecurringQuery(int Days = 30) : IRequest<IReadOnlyList<RecurringReminderDto>>;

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
        var now = DateTime.UtcNow;
        var horizon = now.AddDays(Math.Clamp(request.Days, 1, 60));

        var recurring = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.IsRecurring
                        && t.Unit != null
                        && t.NextDueDate != null
                        && !t.Wallet!.IsArchived)
            .Select(t => new
            {
                t.Id,
                CategoryName = t.Category!.Name,
                CategoryColorHex = t.Category!.ColorHex,
                WalletName = t.Wallet!.Name,
                t.Amount,
                t.Type,
                t.NextDueDate,
                t.Unit,
                t.RecurrenceInterval,
                t.Note
            })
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
                    transaction.CategoryName,
                    transaction.CategoryColorHex,
                    transaction.WalletName,
                    transaction.Amount,
                    transaction.Type,
                    due,
                    transaction.Note));

                due = RecurrenceCalculatorHelper.Advance(
                    due,
                    transaction.Unit!.Value,
                    transaction.RecurrenceInterval ?? 1);
            }
        }

        return reminders
            .OrderBy(reminder => reminder.DueDate)
            .ToList();
    }
}