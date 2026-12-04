using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;

public sealed record UpdateTaskCommand(
    Guid Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    int EstimatedMinutes,
    DateTime? DueDate,
    string? Tags = null,
    Guid? ParentId = null,
    Guid? DocumentId = null,
    int? RemindMinutesBefore = null,
    DateTime? ScheduledStart = null,
    DateTime? ScheduledEnd = null) : IRequest<Unit>;

public sealed record DeleteTaskCommand(Guid Id) : IRequest<Unit>;
