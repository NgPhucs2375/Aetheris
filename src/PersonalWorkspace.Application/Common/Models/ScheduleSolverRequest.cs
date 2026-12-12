using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Common.Models;
/// <summary>
/// Gói dữ liệu đầu vào cho bộ giải xếp lịch bên Rust
/// </summary>
/// <param name="Tasks"></param>
/// <param name="WorkHours"></param>
/// <param name="RangeStartUtc"></param>
/// <param name="RangeEndUtc"></param>
/// <param name="MaxSearchMillis"></param>
public sealed record ScheduleSolverRequest(
    IReadOnlyList<SchedulableTaskItem> Tasks,
    IReadOnlyList<WorkHourSlot> WorkHours,
    DateTime RangeStartUtc,
    DateTime RangeEndUtc,
    int MaxSearchMillis = 500);

public sealed record SchedulableTaskItem(
    Guid TaskId,
    TaskPriority Priority,
    int EstimatedMinutes,
    DateTime? DueDateUtc,
    DateTime? FixedStartUtc,
    DateTime? FixedEndUtc);

public sealed record WorkHourSlot(
    string Start,
    string End);