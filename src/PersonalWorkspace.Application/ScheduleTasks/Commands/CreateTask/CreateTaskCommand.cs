using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;

public sealed record CreateTaskCommand(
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
    DateTime? ScheduledEnd = null) : IRequest<Guid>;
