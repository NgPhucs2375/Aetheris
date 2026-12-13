using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.RescheduleTask;

public sealed record RescheduleTaskCommand(
    Guid Id,
    DateTime NewStart,
    DateTime NewEnd) : IRequest<TaskStatus>;

public sealed class RescheduleTaskCommandHandler : IRequestHandler<RescheduleTaskCommand, TaskStatus>
{
    private readonly IApplicationDbContext _context;

    public RescheduleTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskStatus> Handle(RescheduleTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.ScheduleTasks.FindAsync([request.Id], cancellationToken);
        if (task is null || task.IsDeleted)
        {
            throw new BusinessRuleException(
                DomainErrorCode.EntityNotFound,
                "Công việc không tồn tại.");
        }

        if (task.Status is TaskStatus.Completed or TaskStatus.Cancelled)
        {
            throw new BusinessRuleException(
                DomainErrorCode.TaskAlreadyCompleted,
                "Không thể dời lịch công việc đã hoàn thành hoặc đã hủy.");
        }

        var conflicting = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(candidate => !candidate.IsDeleted
                                && candidate.Id != task.Id
                                && candidate.ScheduledStart < request.NewEnd
                                && candidate.ScheduledEnd > request.NewStart
                                && candidate.Status != TaskStatus.Completed
                                && candidate.Status != TaskStatus.Cancelled)
            .Select(candidate => candidate.Title)
            .FirstOrDefaultAsync(cancellationToken);

        if (conflicting is not null)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InvalidScheduleRange,
                $"Khung giờ mới bị trùng lịch với công việc \"{conflicting}\".");
        }

        if (task.Status is TaskStatus.Backlog or TaskStatus.Overdue)
        {
            var machine = new TaskStateMachine(task.Status);
            machine.Schedule();
            task.Status = machine.State;
        }

        task.ScheduledStart = request.NewStart;
        task.ScheduledEnd = request.NewEnd;

        await _context.SaveChangesAsync(cancellationToken);
        return task.Status;
    }
}