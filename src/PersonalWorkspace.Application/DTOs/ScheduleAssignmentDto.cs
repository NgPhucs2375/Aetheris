namespace PersonalWorkspace.Application.DTOs;

public sealed record ScheduleAssignmentDto(
    Guid TaskId,
    DateTime ScheduledStartUtc,
    DateTime ScheduledEndUtc);

public sealed record SchedulePreviewDto(
    bool Success,
    IReadOnlyList<ScheduleAssignmentDto> Assignments,
    IReadOnlyList<Guid> UnscheduledTaskIds,
    string? WarningMessage);