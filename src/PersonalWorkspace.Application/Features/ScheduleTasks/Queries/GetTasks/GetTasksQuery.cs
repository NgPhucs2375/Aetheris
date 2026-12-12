using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;

public sealed record GetTasksQuery : IRequest<IReadOnlyList<TaskDto>>;

public sealed class GetTasksQueryHandler : IRequestHandler<GetTasksQuery, IReadOnlyList<TaskDto>>
{
    private readonly IApplicationDbContext _context;

    public GetTasksQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TaskDto>> Handle(
        GetTasksQuery request,
        CancellationToken cancellationToken)
    {
        var tasks = await _context.ScheduleTasks
            .OrderBy(task => task.ScheduledStart ?? DateTime.MaxValue)
            .ThenByDescending(task => task.Priority)
            .ToListAsync(cancellationToken);

        var now = DateTime.Now;
        var changed = false;

        foreach (var task in tasks)
        {
            if (task.DueDate is null
                || task.DueDate.Value >= now
                || task.Status is TaskStatus.Completed or TaskStatus.Cancelled or TaskStatus.Overdue)
            {
                continue;
            }

            // A task already rescheduled into a future slot stays Scheduled.
            if (task.ScheduledEnd is not null && task.ScheduledEnd.Value > now)
            {
                continue;
            }

            var machine = new TaskStateMachine(task.Status);
            machine.MarkOverdue();
            task.Status = machine.State;
            changed = true;
        }

        if (changed)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        var documentIds = tasks
            .Where(task => task.DocumentId is not null)
            .Select(task => task.DocumentId!.Value)
            .Distinct()
            .ToList();

        var documentTitles = await _context.VaultDocuments
            .AsNoTracking()
            .Where(document => documentIds.Contains(document.Id))
            .Select(document => new { document.Id, document.Title })
            .ToDictionaryAsync(document => document.Id, document => document.Title, cancellationToken);

        return tasks
            .Select(task => new TaskDto(
                task.Id,
                task.Title,
                task.Description,
                task.Priority,
                task.EstimatedMinutes,
                task.ScheduledStart,
                task.ScheduledEnd,
                task.DueDate,
                task.Status,
                task.Tags,
                task.ParentId,
                task.DocumentId,
                task.RemindMinutesBefore,
                task.DocumentId is not null && documentTitles.TryGetValue(task.DocumentId.Value, out var title)
                    ? title
                    : null))
            .ToList();
    }
}
