namespace PersonalWorkspace.Application.DTOs;

public sealed record ScheduleOverviewDto(
    int BacklogCount,
    int ScheduledCount,
    int InProgressCount,
    int CompletedCount,
    int OverdueCount,
    int DueTodayCount,
    int TotalEstimatedMinutesRemaining,
    IReadOnlyList<ScheduleTaskDto> TodayTasks);