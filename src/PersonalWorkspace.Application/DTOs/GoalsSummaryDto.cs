// PersonalWorkspace.Application/DTOs/GoalsSummaryDto.cs
namespace PersonalWorkspace.Application.DTOs;

public sealed record GoalsSummaryDto(
    int TotalGoals,
    int ActiveGoals,
    int CompletedGoals,
    decimal TotalTargetAmount,
    decimal TotalSavedAmount,
    decimal OverallProgressPercent);