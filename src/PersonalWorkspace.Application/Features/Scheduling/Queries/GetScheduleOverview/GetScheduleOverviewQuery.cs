// GetScheduleOverviewQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetScheduleOverview;

public sealed record GetScheduleOverviewQuery : IRequest<ScheduleOverviewDto>;

public sealed class GetScheduleOverviewQueryHandler
    : IRequestHandler<GetScheduleOverviewQuery, ScheduleOverviewDto>
{
    private readonly IApplicationDbContext _context;

    public GetScheduleOverviewQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ScheduleOverviewDto> Handle(
        GetScheduleOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var todayStart = DateTime.Today;
        var tomorrowStart = todayStart.AddDays(1);

        var allTasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted)
            .Select(t => new
            {
                t.Status,
                t.EstimatedMinutes,
                t.ScheduledStart,
                t.DueDate
            })
            .ToListAsync(cancellationToken);

        var backlogCount = allTasks.Count(t => t.Status == TaskStatus.Backlog);
        var scheduledCount = allTasks.Count(t => t.Status == TaskStatus.Scheduled);
        var inProgressCount = allTasks.Count(t => t.Status == TaskStatus.InProgress);
        var completedCount = allTasks.Count(t => t.Status == TaskStatus.Completed);
        var overdueCount = allTasks.Count(t => t.Status == TaskStatus.Overdue);

        var dueTodayCount = allTasks.Count(t =>
            t.Status != TaskStatus.Completed &&
            ((t.DueDate >= todayStart && t.DueDate < tomorrowStart) ||
             (t.ScheduledStart >= todayStart && t.ScheduledStart < tomorrowStart)));

        var remainingMinutes = allTasks
            .Where(t => t.Status != TaskStatus.Completed)
            .Sum(t => t.EstimatedMinutes);

        var todayTasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.Status != TaskStatus.Completed
                        && ((t.ScheduledStart >= todayStart && t.ScheduledStart < tomorrowStart) ||
                            (t.DueDate >= todayStart && t.DueDate < tomorrowStart) ||
                            t.Status == TaskStatus.Overdue))
            .OrderBy(t => t.ScheduledStart ?? t.DueDate ?? DateTime.MaxValue)
            .ThenByDescending(t => t.Priority)
            .Select(t => new ScheduleTaskDto(
                t.Id,
                t.Title,
                t.Description,
                t.Priority,
                t.EstimatedMinutes,
                t.ScheduledStart,
                t.ScheduledEnd,
                t.DueDate,
                t.Status,
                t.Tags,
                t.ParentId,
                t.Parent != null ? t.Parent.Title : null,
                t.DocumentId,
                t.Document != null ? t.Document.Title : null,
                t.RemindMinutesBefore,
                t.Subtasks.Count(s => !s.IsDeleted),
                t.Subtasks.Count(s => !s.IsDeleted && s.Status == TaskStatus.Completed)))
            .ToListAsync(cancellationToken);

        return new ScheduleOverviewDto(
            backlogCount,
            scheduledCount,
            inProgressCount,
            completedCount,
            overdueCount,
            dueTodayCount,
            remainingMinutes,
            todayTasks);
    }
}