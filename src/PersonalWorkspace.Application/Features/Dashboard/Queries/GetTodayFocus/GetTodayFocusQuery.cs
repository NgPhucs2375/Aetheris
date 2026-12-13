using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Dashboard.Queries.GetTodayFocus;

public sealed record GetTodayFocusQuery(
    int RecurringHorizonDays = 7,
    int GoalDeadlineHorizonDays = 14) : IRequest<TodayFocusDto>;

public sealed class GetTodayFocusQueryHandler
    : IRequestHandler<GetTodayFocusQuery, TodayFocusDto>
{
    private readonly IApplicationDbContext _context;

    public GetTodayFocusQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TodayFocusDto> Handle(
        GetTodayFocusQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var todayStart = now.Date;
        var tomorrowStart = todayStart.AddDays(1);

        // 1. Top 5 công việc cần xử lý hôm nay (Quá hạn / Đang làm / Đã lên lịch hôm nay / Tới hạn hôm nay)
        var todaySchedule = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.Status != TaskStatus.Completed
                        && t.Status != TaskStatus.Cancelled
                        && (t.Status == TaskStatus.Overdue ||
                            t.Status == TaskStatus.InProgress ||
                            (t.ScheduledStart != null && t.ScheduledStart >= todayStart && t.ScheduledStart < tomorrowStart) ||
                            (t.DueDate != null && t.DueDate >= todayStart && t.DueDate < tomorrowStart)))
            .OrderByDescending(t => t.Status == TaskStatus.Overdue)
            .ThenByDescending(t => t.Status == TaskStatus.InProgress)
            .ThenBy(t => t.ScheduledStart ?? t.DueDate ?? DateTime.MaxValue)
            .ThenByDescending(t => t.Priority)
            .Take(5)
            .Select(t => new TodayTaskItemDto(
                t.Id,
                t.Title,
                t.Priority,
                t.Status,
                t.ScheduledStart,
                t.ScheduledEnd,
                t.DueDate))
            .ToListAsync(cancellationToken);

        // 2. Các khoản giao dịch định kỳ sắp đến hạn trong RecurringHorizonDays ngày tới
        var recurringHorizon = now.AddDays(request.RecurringHorizonDays);
        var recurringTemplates = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.IsRecurring
                        && t.Unit != null
                        && t.NextDueDate != null
                        && t.NextDueDate <= recurringHorizon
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

        var upcomingRecurring = new List<UpcomingRecurringItemDto>();
        foreach (var item in recurringTemplates)
        {
            var due = item.NextDueDate!.Value;
            var guard = 0;

            while (due <= recurringHorizon && guard++ < 60)
            {
                upcomingRecurring.Add(new UpcomingRecurringItemDto(
                    item.Id,
                    item.CategoryName,
                    item.CategoryColorHex,
                    item.WalletName,
                    item.Amount,
                    item.Type,
                    due,
                    item.Note));

                due = RecurrenceCalculatorHelper.Advance(
                    due,
                    item.Unit!.Value,
                    item.RecurrenceInterval ?? 1);
            }
        }

        var orderedRecurring = upcomingRecurring
            .OrderBy(r => r.DueDate)
            .Take(5)
            .ToList();

        // 3. Các mục tiêu tiết kiệm đạt >= 75% hoặc sắp đến hạn trong GoalDeadlineHorizonDays ngày tới
        var deadlineHorizon = todayStart.AddDays(request.GoalDeadlineHorizonDays);
        var activeGoals = await _context.Goals
            .AsNoTracking()
            .Where(g => g.CurrentAmount < g.TargetAmount && g.TargetAmount > 0m)
            .ToListAsync(cancellationToken);

        var nearCompletedGoals = activeGoals
            .Select(g =>
            {
                var progress = Math.Round(g.CurrentAmount * 100m / g.TargetAmount, 1);
                return new
                {
                    Goal = g,
                    Progress = progress,
                    IsNearDeadline = g.Deadline.HasValue && g.Deadline.Value <= deadlineHorizon
                };
            })
            .Where(x => x.Progress >= 75m || x.IsNearDeadline)
            .OrderByDescending(x => x.Progress)
            .ThenBy(x => x.Goal.Deadline ?? DateTime.MaxValue)
            .Take(5)
            .Select(x => new NearCompletedGoalItemDto(
                x.Goal.Id,
                x.Goal.Name,
                x.Goal.TargetAmount,
                x.Goal.CurrentAmount,
                x.Progress,
                x.Goal.Deadline))
            .ToList();

        return new TodayFocusDto(
            todaySchedule,
            orderedRecurring,
            nearCompletedGoals);
    }
}