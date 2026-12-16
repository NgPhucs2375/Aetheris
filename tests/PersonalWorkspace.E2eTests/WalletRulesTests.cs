using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application;
using PersonalWorkspace.Desktop;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Infrastructure;
using PersonalWorkspace.Infrastructure.Persistence;

namespace PersonalWorkspace.E2eTests;

public sealed class WalletRulesTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _tempDir;
    private readonly ServiceProvider _provider;

    public WalletRulesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pws-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(Path.Combine(_tempDir, "workspace.db"));
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        db.SystemSettings.Add(new SystemSetting { Key = "VaultRootPath", Value = Path.Combine(_tempDir, "vault") });
        db.SaveChanges();
    }

    public void Dispose()
    {
        _provider.Dispose();
        try
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        catch (IOException)
        {
            // WAL/shm files can linger briefly; harmless in temp dir.
        }
    }

    private (bool Ok, JsonElement Data, string[] Errors) Call(string action, object? payload = null)
    {
        var message = JsonSerializer.Serialize(
            new { requestId = Guid.NewGuid().ToString(), action, payload },
            JsonOptions);

        var response = WebMessageRouter.Handle(message, _provider);

        using var document = JsonDocument.Parse(response);
        var root = document.RootElement;
        return (
            root.GetProperty("success").GetBoolean(),
            root.GetProperty("data").Clone(),
            root.GetProperty("errors").EnumerateArray().Select(error => error.GetString() ?? "").ToArray());
    }

    private static Guid IdOf(JsonElement data) =>
        data.ValueKind == JsonValueKind.String
            ? Guid.Parse(data.GetString()!)
            : data.GetProperty("id").GetGuid();

    [Fact]
    public void ExpenseAboveBalance_IsRejected()
    {
        var wallet = Call("wallets.create", new { name = "Ví ít tiền", balance = 50_000m, currency = "VND" });
        Assert.True(wallet.Ok);
        var walletId = IdOf(wallet.Data);

        var category = Call("categories.create", new
        {
            name = "Chi tiêu",
            type = 2,
            monthlyLimit = (decimal?)null,
            colorHex = "#FF6B6B"
        });
        Assert.True(category.Ok);
        var categoryId = IdOf(category.Data);

        var overspend = Call("transactions.create", new
        {
            walletId,
            categoryId,
            amount = 20_000_000m,
            type = 2,
            transactionDate = DateTime.UtcNow
        });
        Assert.False(overspend.Ok);
        Assert.Contains(overspend.Errors, error => error.Contains("Số dư"));

        var exact = Call("transactions.create", new
        {
            walletId,
            categoryId,
            amount = 50_000m,
            type = 2,
            transactionDate = DateTime.UtcNow
        });
        Assert.True(exact.Ok, string.Join("; ", exact.Errors));

        var wallets = Call("wallets.list");
        var updated = wallets.Data.EnumerateArray().First(item => item.GetProperty("id").GetGuid() == walletId);
        Assert.Equal(0m, updated.GetProperty("balance").GetDecimal());
    }

    [Fact]
    public void DeleteWallet_AllowedOnlyWithoutTransactions()
    {
        var wallet = Call("wallets.create", new { name = "Ví cần xóa", balance = 100_000m, currency = "VND" });
        var walletId = IdOf(wallet.Data);

        var category = Call("categories.create", new
        {
            name = "Tạm",
            type = 2,
            monthlyLimit = (decimal?)null,
            colorHex = "#FF6B6B"
        });
        var categoryId = IdOf(category.Data);

        Call("transactions.create", new
        {
            walletId,
            categoryId,
            amount = 10_000m,
            type = 2,
            transactionDate = DateTime.UtcNow
        });

        var blocked = Call("wallets.delete", new { id = walletId });
        Assert.False(blocked.Ok);
        Assert.Contains(blocked.Errors, error => error.Contains("Lưu trữ"));

        var empty = Call("wallets.create", new { name = "Ví rỗng", balance = 0m, currency = "VND" });
        var emptyId = IdOf(empty.Data);
        var deleted = Call("wallets.delete", new { id = emptyId });
        Assert.True(deleted.Ok, string.Join("; ", deleted.Errors));
    }

    [Fact]
    public void SeedIfEmpty_AddsDefaultCategories()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        CategorySeeder.SeedIfEmpty(db);
        CategorySeeder.SeedIfEmpty(db); // second call must not duplicate

        var categories = Call("categories.list");
        Assert.True(categories.Ok);
        var names = categories.Data.EnumerateArray()
            .Select(item => item.GetProperty("name").GetString())
            .ToArray();
        Assert.Contains("Ăn uống", names);
        Assert.Contains("Lương", names);
        Assert.Equal(names.Length, names.Distinct().Count());
    }

    [Fact]
    public void ExchangeRates_DefaultUpdateAndConvertDashboardTotal()
    {
        Call("wallets.create", new { name = "Tiền mặt", balance = 50_000m, currency = "VND" });
        Call("wallets.create", new { name = "ACB USD", balance = 100m, currency = "USD" });

        var settings = Call("settings.get");
        Assert.True(settings.Ok);
        var usdRate = settings.Data.GetProperty("exchangeRates").EnumerateArray()
            .First(rate => rate.GetProperty("currency").GetString() == "USD")
            .GetProperty("rateToVnd")
            .GetDecimal();
        Assert.Equal(25450m, usdRate);

        var updated = Call("settings.exchangerates.update", new
        {
            rates = new[]
            {
                new { currency = "USD", rateToVnd = 26000m },
                new { currency = "JPY", rateToVnd = 170m }
            }
        });
        Assert.True(updated.Ok, string.Join("; ", updated.Errors));

        var summary = Call("dashboard.summary");
        Assert.True(summary.Ok, string.Join("; ", summary.Errors));
        Assert.Equal(50_000m + 100m * 26000m, summary.Data.GetProperty("walletTotalVnd").GetDecimal());
    }

    [Fact]
    public void CategorySpendingSummary_ConvertsForeignCurrencyToVnd()
    {
        var wallet = Call("wallets.create", new { name = "Ví USD", balance = 10m, currency = "USD" });
        var walletId = IdOf(wallet.Data);
        var category = Call("categories.create", new
        {
            name = "Chi phí USD",
            type = 2,
            monthlyLimit = 50_000m,
            colorHex = "#FF6B6B"
        });
        var categoryId = IdOf(category.Data);
        var now = DateTime.UtcNow;

        var updatedRates = Call("settings.exchangerates.update", new
        {
            rates = new[] { new { currency = "USD", rateToVnd = 25_000m } }
        });
        Assert.True(updatedRates.Ok, string.Join("; ", updatedRates.Errors));

        var transaction = Call("transactions.create", new
        {
            walletId,
            categoryId,
            amount = 2m,
            type = 2,
            transactionDate = new DateTime(now.Year, now.Month, 10, 12, 0, 0, DateTimeKind.Utc)
        });
        Assert.True(transaction.Ok, string.Join("; ", transaction.Errors));

        var summary = Call("categories.spending", new { year = now.Year, month = now.Month });
        Assert.True(summary.Ok, string.Join("; ", summary.Errors));
        var categorySummary = summary.Data.EnumerateArray()
            .Single(item => item.GetProperty("categoryId").GetGuid() == categoryId);

        Assert.Equal(50_000m, categorySummary.GetProperty("actualSpent").GetDecimal());
        Assert.Equal(100m, categorySummary.GetProperty("usagePercent").GetDecimal());
    }
}
