// GetUpcomingRemindersQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetUpcomingReminders;

public sealed record TaskReminderDto(
    Guid TaskId,
    string Title,
    TaskPriority Priority,
    DateTime TargetTime,
    DateTime RemindAt,
    int RemindMinutesBefore);

public sealed record GetUpcomingRemindersQuery(int WindowMinutes = 60)
    : IRequest<IReadOnlyList<TaskReminderDto>>;

public sealed class GetUpcomingRemindersQueryHandler
    : IRequestHandler<GetUpcomingRemindersQuery, IReadOnlyList<TaskReminderDto>>
{
    private readonly IApplicationDbContext _context;

    public GetUpcomingRemindersQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TaskReminderDto>> Handle(
        GetUpcomingRemindersQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var horizon = now.AddMinutes(request.WindowMinutes);

        var candidates = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.RemindMinutesBefore != null
                        && t.Status != TaskStatus.Completed
                        && (t.ScheduledStart != null || t.DueDate != null))
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.Priority,
                TargetTime = t.ScheduledStart ?? t.DueDate!.Value,
                RemindMinutesBefore = t.RemindMinutesBefore!.Value
            })
            .ToListAsync(cancellationToken);

        return candidates
            .Select(c => new TaskReminderDto(
                c.Id,
                c.Title,
                c.Priority,
                c.TargetTime,
                c.TargetTime.AddMinutes(-c.RemindMinutesBefore),
                c.RemindMinutesBefore))
            .Where(r => r.RemindAt >= now.AddMinutes(-5) && r.RemindAt <= horizon)
            .OrderBy(r => r.RemindAt)
            .ToList();
    }
}