using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Scheduling.Commands.PreviewSchedule;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;

public sealed class ApplyScheduleCommandHandler : IRequestHandler<ApplyScheduleCommand, int>
{
    private readonly IApplicationDbContext _context;

    public ApplyScheduleCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> Handle(ApplyScheduleCommand request, CancellationToken cancellationToken)
    {
        var scheduled = 0;

        foreach (var assignment in request.Assignments)
        {
            if (!Guid.TryParse(assignment.TaskId, out var taskId))
            {
                continue;
            }

            var task = await _context.ScheduleTasks.FindAsync([taskId], cancellationToken);
            if (task is null)
            {
                continue;
            }

            var machine = new TaskStateMachine(task.Status);
            machine.Schedule();

            task.ScheduledStart = DateTimeOffset.FromUnixTimeMilliseconds(assignment.StartMs).LocalDateTime;
            task.ScheduledEnd = DateTimeOffset.FromUnixTimeMilliseconds(assignment.EndMs).LocalDateTime;
            task.Status = machine.State;
            scheduled++;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return scheduled;
    }
}
