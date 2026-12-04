using System.Text.Json;
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.Settings;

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
        var workHoursJson = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "WorkHoursJson",
            () => WorkspaceSettings.DefaultWorkHoursJson,
            cancellationToken);

        var vaultRoot = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "VaultRootPath",
            () => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault"),
            cancellationToken);

        var autoLockRaw = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "VaultAutoLockMinutes",
            () => "10",
            cancellationToken);
        var autoLockMinutes = int.TryParse(autoLockRaw, out var parsedAutoLock)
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
