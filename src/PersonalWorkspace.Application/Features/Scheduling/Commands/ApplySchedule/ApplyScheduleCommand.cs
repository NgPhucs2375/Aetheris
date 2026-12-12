using MediatR;
using PersonalWorkspace.Application.Scheduling.Commands.PreviewSchedule;

namespace PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;

public sealed record ApplyScheduleCommand(IReadOnlyList<ScheduleAssignmentDto> Assignments) : IRequest<int>;
