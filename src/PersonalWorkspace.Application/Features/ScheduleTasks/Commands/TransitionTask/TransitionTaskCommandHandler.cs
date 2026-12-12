using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;

public sealed class TransitionTaskCommandHandler : IRequestHandler<TransitionTaskCommand, TaskStatus>
{
    private readonly IApplicationDbContext _context;

    public TransitionTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskStatus> Handle(TransitionTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.ScheduleTasks.FindAsync([request.Id], cancellationToken)
                   ?? throw new DomainException("Công việc không tồn tại.");

        var machine = new TaskStateMachine(task.Status);

        switch (request.Action.ToLowerInvariant())
        {
            case "start":
                machine.Start();
                break;
            case "complete":
                machine.Complete();
                break;
            case "cancel":
                machine.Cancel();
                break;
            case "markoverdue":
            case "mark_overdue":
                machine.MarkOverdue();
                break;
            case "schedule":
                if (request.ScheduledStart is null || request.ScheduledEnd is null)
                {
                    throw new DomainException("Cần thời gian bắt đầu và kết thúc để xếp lịch.");
                }
                machine.Schedule();
                task.ScheduledStart = request.ScheduledStart;
                task.ScheduledEnd = request.ScheduledEnd;
                break;
            default:
                throw new DomainException($"Hành động '{request.Action}' không hợp lệ.");
        }

        task.Status = machine.State;
        await _context.SaveChangesAsync(cancellationToken);

        return task.Status;
    }
}
