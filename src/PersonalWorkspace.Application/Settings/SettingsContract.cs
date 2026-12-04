using MediatR;

namespace PersonalWorkspace.Application.Settings;

public sealed record WorkPeriodDto(string Start, string End);

public sealed record ExchangeRateDto(string Currency, decimal RateToVnd);

public sealed record SettingsDto(
    IReadOnlyList<WorkPeriodDto> WorkHours,
    string VaultRootPath,
    int VaultAutoLockMinutes,
    IReadOnlyList<ExchangeRateDto> ExchangeRates);

public sealed record GetSettingsQuery : IRequest<SettingsDto>;

public sealed record UpdateWorkHoursCommand(IReadOnlyList<WorkPeriodDto> Periods) : IRequest<Unit>;

public sealed record UpdateExchangeRatesCommand(IReadOnlyList<ExchangeRateDto> Rates) : IRequest<Unit>;

public sealed record UpdateVaultAutoLockCommand(int Minutes) : IRequest<Unit>;

public sealed record UpdateVaultRootCommand(string Path, bool MigrateExisting = true)
    : IRequest<VaultRootUpdateResult>;

public sealed record VaultRootUpdateResult(string VaultRootPath, int MigratedFiles);
