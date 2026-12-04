using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;

public sealed record UpdateTaskCommand(
    Guid Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    int EstimatedMinutes,
    DateTime? DueDate) : IRequest<Unit>;

public sealed record DeleteTaskCommand(Guid Id) : IRequest<Unit>;
