using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;

public sealed record CreateTaskCommand(
    string Title,
    string? Description,
    TaskPriority Priority,
    int EstimatedMinutes,
    DateTime? DueDate) : IRequest<Guid>;
