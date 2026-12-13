namespace PersonalWorkspace.Application.DTOs;

public sealed record DailyTimeBlockingDto(
    DateTime Date,
    int TotalWorkMinutes,
    int ScheduledMinutes,
    int CompletedMinutes,
    int FreeMinutes,
    decimal UtilizationPercent,
    IReadOnlyList<ScheduleTaskDto> Tasks);