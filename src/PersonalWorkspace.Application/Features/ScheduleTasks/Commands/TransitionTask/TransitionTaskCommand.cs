using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;

public sealed record TransitionTaskCommand(
    Guid Id,
    string Action,
    DateTime? ScheduledStart = null,
    DateTime? ScheduledEnd = null) : IRequest<TaskStatus>;

public sealed class TransitionTaskCommandHandler : IRequestHandler<TransitionTaskCommand, TaskStatus>
{
    private readonly IApplicationDbContext _context;

    public TransitionTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskStatus> Handle(TransitionTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.ScheduleTasks.FindAsync([request.Id], cancellationToken);
        if (task is null || task.IsDeleted)
        {
            throw new BusinessRuleException(
                DomainErrorCode.EntityNotFound,
                "Công việc không tồn tại.");
        }

        var machine = new TaskStateMachine(task.Status);

        switch (request.Action.Trim().ToLowerInvariant())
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
            case "reopen":
                machine.Reopen();
                break;
            case "unschedule":
                machine.Unschedule();
                task.ScheduledStart = null;
                task.ScheduledEnd = null;
                break;
            case "markoverdue":
            case "mark_overdue":
                machine.MarkOverdue();
                break;
            case "schedule":
                if (request.ScheduledStart is null || request.ScheduledEnd is null)
                {
                    throw new BusinessRuleException(
                        DomainErrorCode.InvalidScheduleRange,
                        "Cần cung cấp thời gian bắt đầu và kết thúc để xếp lịch.");
                }

                if (request.ScheduledEnd <= request.ScheduledStart)
                {
                    throw new BusinessRuleException(
                        DomainErrorCode.InvalidScheduleRange,
                        "Giờ kết thúc phải sau giờ bắt đầu.");
                }

                var conflicting = await _context.ScheduleTasks
                    .AsNoTracking()
                    .Where(candidate => !candidate.IsDeleted
                                        && candidate.Id != task.Id
                                        && candidate.ScheduledStart < request.ScheduledEnd
                                        && candidate.ScheduledEnd > request.ScheduledStart
                                        && candidate.Status != TaskStatus.Completed
                                        && candidate.Status != TaskStatus.Cancelled)
                    .Select(candidate => candidate.Title)
                    .FirstOrDefaultAsync(cancellationToken);

                if (conflicting is not null)
                {
                    throw new BusinessRuleException(
                        DomainErrorCode.InvalidScheduleRange,
                        $"Trùng lịch với công việc \"{conflicting}\".");
                }

                machine.Schedule();
                task.ScheduledStart = request.ScheduledStart;
                task.ScheduledEnd = request.ScheduledEnd;
                break;
            default:
                throw new BusinessRuleException(
                    DomainErrorCode.InvalidStateTransition,
                    $"Hành động chuyển trạng thái '{request.Action}' không hợp lệ.");
        }

        task.Status = machine.State;
        await _context.SaveChangesAsync(cancellationToken);

        return task.Status;
    }
}