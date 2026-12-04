using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;

public sealed record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    int EstimatedMinutes,
    DateTime? ScheduledStart,
    DateTime? ScheduledEnd,
    DateTime? DueDate,
    TaskStatus Status,
    string? Tags,
    Guid? ParentId,
    Guid? DocumentId,
    int? RemindMinutesBefore,
    string? DocumentTitle);
