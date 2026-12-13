using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.DTOs;

public sealed record TodayTaskItemDto(
    Guid Id,
    string Title,
    TaskPriority Priority,
    TaskStatus Status,
    DateTime? ScheduledStart,
    DateTime? ScheduledEnd,
    DateTime? DueDate);

public sealed record UpcomingRecurringItemDto(
    Guid TransactionId,
    string CategoryName,
    string? CategoryColorHex,
    string WalletName,
    decimal Amount,
    TransactionType Type,
    DateTime DueDate,
    string? Note);

public sealed record NearCompletedGoalItemDto(
    Guid Id,
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    decimal ProgressPercent,
    DateTime? Deadline);

public sealed record TodayFocusDto(
    IReadOnlyList<TodayTaskItemDto> TodaySchedule,
    IReadOnlyList<UpcomingRecurringItemDto> UpcomingRecurring,
    IReadOnlyList<NearCompletedGoalItemDto> NearCompletedGoals);