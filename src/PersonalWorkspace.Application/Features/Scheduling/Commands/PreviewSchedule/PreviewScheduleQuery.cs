using MediatR;

namespace PersonalWorkspace.Application.Scheduling.Commands.PreviewSchedule;

public sealed record ScheduleAssignmentDto(string TaskId, string BlockId, long StartMs, long EndMs);

public sealed record SchedulePreviewDto(
    IReadOnlyList<ScheduleAssignmentDto> Assignments,
    IReadOnlyList<string> Unassigned);

public sealed record PreviewScheduleQuery : IRequest<SchedulePreviewDto>;
