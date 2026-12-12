// ScheduleAssignmentDto.cs
namespace PersonalWorkspace.Application.DTOs;

public sealed record ScheduleAssignmentDto(
    string TaskId,
    string BlockId,
    long StartMs,
    long EndMs);

public sealed record SchedulePreviewDto(
    IReadOnlyList<ScheduleAssignmentDto> Assignments,
    IReadOnlyList<string> Unassigned);