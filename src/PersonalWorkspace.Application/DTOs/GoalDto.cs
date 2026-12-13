namespace PersonalWorkspace.Application.DTOs;

public sealed record GoalDto(
    Guid Id,
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    decimal RemainingAmount,
    decimal ProgressPercent,
    bool IsCompleted,
    DateTime? Deadline,
    DateTime CreatedAt);