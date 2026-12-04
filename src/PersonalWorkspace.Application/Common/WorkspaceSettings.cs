using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Common;

internal static class WorkspaceSettings
{
    public const string DefaultWorkHoursJson =
        """[{"start":"08:00","end":"11:30"},{"start":"13:30","end":"17:30"},{"start":"19:30","end":"22:00"}]""";

    public const string DefaultExchangeRatesJson =
        """{"USD":25450,"EUR":27400,"GBP":32000,"JPY":168,"CNY":3450}""";

    public const string LedgerLockedMonthKey = "LedgerLockedMonth";

    public static async Task<DateTime?> GetLedgerLockedUntilAsync(
        IApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var month = await GetOrCreateAsync(context, LedgerLockedMonthKey, () => string.Empty, cancellationToken);
        if (string.IsNullOrWhiteSpace(month)) return null;
        if (!DateTime.TryParseExact(month, "yyyy-MM", null, System.Globalization.DateTimeStyles.None, out var firstDay))
        {
            return null;
        }

        // "yyyy-MM" là tháng dương lịch địa phương; trả về mốc UTC để so sánh
        // đúng với transactionDate (lưu dạng ticks UTC).
        return DateTime.SpecifyKind(firstDay, DateTimeKind.Local)
            .AddMonths(1)
            .AddSeconds(-1)
            .ToUniversalTime();
    }

    public static async Task SetLedgerLockedMonthAsync(
        IApplicationDbContext context,
        string? month,
        CancellationToken cancellationToken)
    {
        var setting = await context.SystemSettings.FindAsync([LedgerLockedMonthKey], cancellationToken);
        if (setting is null)
        {
            context.SystemSettings.Add(new SystemSetting { Key = LedgerLockedMonthKey, Value = month ?? string.Empty });
        }
        else
        {
            setting.Value = month ?? string.Empty;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public static async Task<Dictionary<string, decimal>> GetExchangeRatesAsync(
        IApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var json = await GetOrCreateAsync(
            context,
            "ExchangeRatesJson",
            () => DefaultExchangeRatesJson,
            cancellationToken);

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, decimal>>(json) ?? [];
        }
        catch (JsonException)
        {
            return JsonSerializer.Deserialize<Dictionary<string, decimal>>(DefaultExchangeRatesJson) ?? [];
        }
    }

    public static async Task<string> GetOrCreateAsync(
        IApplicationDbContext context,
        string key,
        Func<string> valueFactory,
        CancellationToken cancellationToken)
    {
        var setting = await context.SystemSettings.FindAsync([key], cancellationToken);
        if (setting is not null)
        {
            return setting.Value;
        }

        var value = valueFactory();
        context.SystemSettings.Add(new SystemSetting { Key = key, Value = value });
        await context.SaveChangesAsync(cancellationToken);
        return value;
    }
}
