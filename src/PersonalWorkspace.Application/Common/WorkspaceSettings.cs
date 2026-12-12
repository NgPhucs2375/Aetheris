using System.Text.Json;
using System.Globalization;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Common;
// Tủ chứa cấu hình hệ thống 
// Lưu dưới dạng cặp Key - Value trong bảng SystemSettings
internal static class WorkspaceSettings
{
    public const string DefaultWorkHoursJson =
        """[{"start":"08:00","end":"11:30"},{"start":"13:30","end":"17:30"},{"start":"19:30","end":"22:00"}]""";

    public const string DefaultExchangeRatesJson =
        """{"USD":25450,"EUR":27400,"GBP":32000,"JPY":168,"CNY":3450}""";

    public const string LedgerLockedMonthKey = "LedgerLockedMonth";
    public const string ExchangeRatesKey = "ExchangeRatesJson";
    public const string VaultRootPathKey = "VaultRootPath";

    // Function to get the ledger locked until date from the system settings.
    public static async Task<DateTime?> GetLedgerLockedUntilAsync(
        IApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var month = await GetOrCreateAsync(context, LedgerLockedMonthKey, () => string.Empty, cancellationToken);
        if (string.IsNullOrWhiteSpace(month))
        { 
            return null;
        };

        if (!DateTime.TryParseExact(month, "yyyy-MM", null,DateTimeStyles.None, out var firstDay))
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

    // Function be static to set the ledger locked month in the system settings.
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

    // Function be static to get the exchange rates from the system settings.
    public static async Task<Dictionary<string, decimal>> GetExchangeRatesAsync(
        IApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var json = await GetOrCreateAsync(
            context,
            ExchangeRatesKey,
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
    /// <summary>
    /// Đọc thuần túy: không gọi SaveChangesAsync() để tránh side-effect lên DbContext đang tracking.
    /// </summary>
    public static async Task<string> GetOrDefaultAsync(
        IApplicationDbContext context,
        string key,
        string defaultValue,
        CancellationToken cancellationToken)
    {
        var setting = await context.SystemSettings.FindAsync([key], cancellationToken);
        return setting is not null ? setting.Value : defaultValue;
    }

    /// <summary>
    /// Chỉ dùng khi khởi tạo cấu hình lần đầu (Seed / Settings UI) vì có gọi SaveChangesAsync().
    /// </summary>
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

    public static string DefaultVaultRootPath =>
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault");

    public static Task<string> GetVaultRootPathAsync(
        IApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        return GetOrDefaultAsync(context, VaultRootPathKey, DefaultVaultRootPath, cancellationToken);
    }
}
