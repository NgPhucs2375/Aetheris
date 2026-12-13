using System.Text.Json;
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Settings.Commands.ResetSettingsToDefault;

public sealed record ResetSettingsToDefaultCommand : IRequest<SettingsDto>;

public sealed class ResetSettingsToDefaultCommandHandler
    : IRequestHandler<ResetSettingsToDefaultCommand, SettingsDto>
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    private readonly IApplicationDbContext _context;

    public ResetSettingsToDefaultCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SettingsDto> Handle(
        ResetSettingsToDefaultCommand request,
        CancellationToken cancellationToken)
    {
        await UpsertSettingAsync("WorkHoursJson", WorkspaceSettings.DefaultWorkHoursJson, cancellationToken);
        await UpsertSettingAsync("VaultAutoLockMinutes", "10", cancellationToken);
        await UpsertSettingAsync("ExchangeRatesJson", "{}", cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        var vaultRootSetting = await _context.SystemSettings.FindAsync(["VaultRootPath"], cancellationToken);
        var vaultRoot = vaultRootSetting?.Value is { Length: > 0 } configuredRoot
            ? configuredRoot
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault");

        var periods = JsonSerializer.Deserialize<List<WorkPeriodDto>>(
            WorkspaceSettings.DefaultWorkHoursJson,
            Options) ?? [];

        var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
        var exchangeRates = rates
            .OrderBy(pair => pair.Key)
            .Select(pair => new ExchangeRateDto(pair.Key, pair.Value))
            .ToList();

        return new SettingsDto(periods, vaultRoot, 10, exchangeRates);
    }

    private async Task UpsertSettingAsync(string key, string value, CancellationToken cancellationToken)
    {
        var setting = await _context.SystemSettings.FindAsync([key], cancellationToken);
        if (setting is null)
        {
            _context.SystemSettings.Add(new SystemSetting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
        }
    }
}