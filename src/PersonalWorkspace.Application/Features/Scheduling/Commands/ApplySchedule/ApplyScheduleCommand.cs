// ApplyScheduleCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;

public sealed record ApplyScheduleCommand(IReadOnlyList<ScheduleAssignmentDto> Assignments) : IRequest<int>;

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

            if (assignment.EndMs <= assignment.StartMs)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.InvalidScheduleRange,
                    "Khung thời gian phân lịch không hợp lệ (thời gian kết thúc phải sau thời gian bắt đầu).");
            }

            var task = await _context.ScheduleTasks.FindAsync([taskId], cancellationToken);
            if (task is null || task.IsDeleted)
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