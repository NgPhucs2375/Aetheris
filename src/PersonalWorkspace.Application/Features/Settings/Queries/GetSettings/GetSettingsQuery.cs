using System.Text.Json;
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Settings.Queries.GetSettings;

public sealed record GetSettingsQuery : IRequest<SettingsDto>;

public sealed class GetSettingsQueryHandler : IRequestHandler<GetSettingsQuery, SettingsDto>
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private readonly IApplicationDbContext _context;

    public GetSettingsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SettingsDto> Handle(GetSettingsQuery request, CancellationToken cancellationToken)
    {
        var workHoursSetting = await _context.SystemSettings.FindAsync(["WorkHoursJson"], cancellationToken);
        var workHoursJson = workHoursSetting?.Value is { Length: > 0 } configuredHours
            ? configuredHours
            : WorkspaceSettings.DefaultWorkHoursJson;

        var vaultRootSetting = await _context.SystemSettings.FindAsync(["VaultRootPath"], cancellationToken);
        var vaultRoot = vaultRootSetting?.Value is { Length: > 0 } configuredRoot
            ? configuredRoot
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault");

        var autoLockSetting = await _context.SystemSettings.FindAsync(["VaultAutoLockMinutes"], cancellationToken);
        var autoLockMinutes = int.TryParse(autoLockSetting?.Value, out var parsedAutoLock)
            ? Math.Clamp(parsedAutoLock, 1, 120)
            : 10;

        var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
        var exchangeRates = rates
            .OrderBy(pair => pair.Key)
            .Select(pair => new ExchangeRateDto(pair.Key, pair.Value))
            .ToList();

        List<WorkPeriodDto> periods;
        try
        {
            periods = JsonSerializer.Deserialize<List<WorkPeriodDto>>(workHoursJson, Options) ?? [];
        }
        catch (JsonException)
        {
            periods = JsonSerializer.Deserialize<List<WorkPeriodDto>>(
                WorkspaceSettings.DefaultWorkHoursJson, Options) ?? [];
        }

        return new SettingsDto(periods, vaultRoot, autoLockMinutes, exchangeRates);
    }
}