using MediatR;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;

public sealed record TransitionTaskCommand(
    Guid Id,
    string Action,
    DateTime? ScheduledStart = null,
    DateTime? ScheduledEnd = null) : IRequest<TaskStatus>;
