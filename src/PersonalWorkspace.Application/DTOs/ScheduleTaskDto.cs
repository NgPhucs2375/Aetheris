// ScheduleTaskDto.cs
using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.DTOs;

public sealed record ScheduleTaskDto(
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
    string? ParentTitle,
    Guid? DocumentId,
    string? DocumentTitle,
    int? RemindMinutesBefore,
    int SubtaskCount,
    int CompletedSubtaskCount);