using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.MarkOverdueTasks;

public sealed record MarkOverdueTasksCommand : IRequest<int>;

public sealed class MarkOverdueTasksCommandHandler : IRequestHandler<MarkOverdueTasksCommand, int>
{
    private readonly IApplicationDbContext _context;

    public MarkOverdueTasksCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> Handle(MarkOverdueTasksCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.Now;

        var candidates = await _context.ScheduleTasks
            .Where(task => !task.IsDeleted
                           && task.DueDate != null
                           && task.DueDate < now
                           && task.Status != TaskStatus.Completed
                           && task.Status != TaskStatus.Cancelled
                           && task.Status != TaskStatus.Overdue)
            .ToListAsync(cancellationToken);

        var updated = 0;

        foreach (var task in candidates)
        {
            if (task.ScheduledEnd is not null && task.ScheduledEnd.Value > now)
            {
                continue;
            }

            var machine = new TaskStateMachine(task.Status);
            machine.MarkOverdue();
            task.Status = machine.State;
            updated++;
        }

        if (updated > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        return updated;
    }
}