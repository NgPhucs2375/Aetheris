using MediatR;

namespace PersonalWorkspace.Application.Settings;

public sealed record WorkPeriodDto(string Start, string End);

public sealed record SettingsDto(IReadOnlyList<WorkPeriodDto> WorkHours, string VaultRootPath);

public sealed record GetSettingsQuery : IRequest<SettingsDto>;

public sealed record UpdateWorkHoursCommand(IReadOnlyList<WorkPeriodDto> Periods) : IRequest<Unit>;
