namespace PersonalWorkspace.Application.DTOs;

public sealed record WorkPeriodDto(string Start, string End);

public sealed record ExchangeRateDto(string Currency, decimal RateToVnd);

public sealed record SettingsDto(
    IReadOnlyList<WorkPeriodDto> WorkHours,
    string VaultRootPath,
    int VaultAutoLockMinutes,
    IReadOnlyList<ExchangeRateDto> ExchangeRates);

public sealed record VaultRootUpdateResult(string VaultRootPath, int MigratedFiles);