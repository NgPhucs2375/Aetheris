namespace PersonalWorkspace.Application.Common.Models;
/// <summary>
/// Kết quả phương án xếp lịch trả về từ Rust
/// </summary>
/// <param name="Success"></param>
/// <param name="Assignments"></param>
/// <param name="UnscheduledTaskIds"></param>
/// <param name="WarningMessage"></param>
public sealed record ScheduleSolverResult(
    bool Success,
    IReadOnlyList<ScheduledSlotAssignment> Assignments,
    IReadOnlyList<Guid> UnscheduledTaskIds,
    string? WarningMessage);

public sealed record ScheduledSlotAssignment(
    Guid TaskId,
    DateTime ScheduledStartUtc,
    DateTime ScheduledEndUtc);