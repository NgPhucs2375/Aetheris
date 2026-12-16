using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application;
using PersonalWorkspace.Desktop;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Infrastructure;
using PersonalWorkspace.Infrastructure.Persistence;

namespace PersonalWorkspace.E2eTests;

public sealed class LedgerTemplatesAndLockTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _tempDir;
    private readonly ServiceProvider _provider;

    public LedgerTemplatesAndLockTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pws-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var databasePath = Path.Combine(_tempDir, "workspace.db");

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(databasePath);
        _provider = services.BuildServiceProvider();

        using (var scope = _provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.Migrate();
            db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");

            db.SystemSettings.Add(new SystemSetting { Key = "VaultRootPath", Value = Path.Combine(_tempDir, "vault") });
            db.SaveChanges();
        }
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

    private (Guid WalletId, Guid ExpenseCategoryId, Guid IncomeCategoryId) SeedFinance()
    {
        var wallet = Call("wallets.create", new { name = "Ví chính", balance = 5_000_000m, currency = "VND" });
        Assert.True(wallet.Ok, string.Join("; ", wallet.Errors));
        var expense = Call("categories.create", new
        {
            name = "Ăn uống",
            type = 2,
            monthlyLimit = (decimal?)null,
            colorHex = "#FF6B6B"
        });
        Assert.True(expense.Ok, string.Join("; ", expense.Errors));
        var income = Call("categories.create", new
        {
            name = "Lương",
            type = 1,
            monthlyLimit = (decimal?)null,
            colorHex = "#12B76A"
        });
        Assert.True(income.Ok, string.Join("; ", income.Errors));
        return (IdOf(wallet.Data), IdOf(expense.Data), IdOf(income.Data));
    }

    [Fact]
    public void TaskCreated_WithSchedule_RequiresEndAndRoundTripsAsUtc()
    {
        var start = DateTime.UtcNow.AddDays(1).Date.AddHours(9);

        var missingEnd = Call("tasks.create", new
        {
            title = "Thiếu giờ kết thúc",
            description = (string?)null,
            priority = 2,
            estimatedMinutes = 30,
            dueDate = (DateTime?)null,
            scheduledStart = start
        });
        Assert.False(missingEnd.Ok);
        Assert.Contains(missingEnd.Errors, error => error.Contains("kết thúc", StringComparison.Ordinal));

        var created = Call("tasks.create", new
        {
            title = "Ôn thi giữa kỳ",
            description = (string?)null,
            priority = 2,
            estimatedMinutes = 30,
            dueDate = (DateTime?)null,
            scheduledStart = start,
            scheduledEnd = start.AddHours(1)
        });
        Assert.True(created.Ok, string.Join("; ", created.Errors));

        var tasks = Call("tasks.list");
        Assert.True(tasks.Ok);
        var item = tasks.Data.EnumerateArray().Single(task => task.GetProperty("title").GetString() == "Ôn thi giữa kỳ");
        var rawStart = item.GetProperty("scheduledStart").GetString()!;
        var rawEnd = item.GetProperty("scheduledEnd").GetString()!;
        Assert.True(rawStart.EndsWith("Z", StringComparison.Ordinal),
            $"scheduledStart phải về dạng UTC cho UI: nhận '{rawStart}'");
        Assert.True(rawEnd.EndsWith("Z", StringComparison.Ordinal),
            $"scheduledEnd phải về dạng UTC cho UI: nhận '{rawEnd}'");
    }

    [Fact]
    public void Templates_CrudApply_ProducesTransactionAndMovesWallet()
    {
        var (walletId, expenseId, incomeId) = SeedFinance();

        var mismatched = Call("templates.create", new
        {
            name = "Mẫu sai loại",
            type = 1,
            walletId,
            categoryId = expenseId,
            amount = 100_000m,
            note = (string?)null,
            dayOfMonth = 5
        });
        Assert.False(mismatched.Ok);
        Assert.Contains(mismatched.Errors, error => error.Contains("không khớp", StringComparison.Ordinal));

        var created = Call("templates.create", new
        {
            name = "Tiền nhà",
            type = 2,
            walletId,
            categoryId = expenseId,
            amount = 3_500_000m,
            note = "Chuyển khoản chủ nhà",
            dayOfMonth = 28
        });
        Assert.True(created.Ok, string.Join("; ", created.Errors));
        var templateId = IdOf(created.Data);

        var list = Call("templates.list");
        Assert.True(list.Ok);
        var dto = list.Data.EnumerateArray().Single(template => template.GetProperty("id").GetGuid() == templateId);
        Assert.Equal("Tiền nhà", dto.GetProperty("name").GetString());
        Assert.Equal(28, dto.GetProperty("dayOfMonth").GetInt32());
        Assert.Equal("Ví chính", dto.GetProperty("walletName").GetString());
        Assert.Equal("Ăn uống", dto.GetProperty("categoryName").GetString());

        var badName = Call("templates.create", new
        {
            name = "",
            type = 2,
            walletId,
            categoryId = expenseId,
            amount = 100_000m,
            note = (string?)null,
            dayOfMonth = 5
        });
        Assert.False(badName.Ok);
        Assert.NotEmpty(badName.Errors);

        var applied = Call("templates.apply", new { id = templateId });
        Assert.True(applied.Ok, string.Join("; ", applied.Errors));

        var now = DateTime.Now;
        var transactions = Call("transactions.list", new { year = now.Year, month = now.Month });
        Assert.True(transactions.Ok);
        var tx = transactions.Data.EnumerateArray()
            .Single(item => item.GetProperty("note").GetString() == "Chuyển khoản chủ nhà");
        Assert.Equal(3_500_000m, tx.GetProperty("amount").GetDecimal());
        Assert.Equal(2, tx.GetProperty("type").GetInt32());

        var wallets = Call("wallets.list");
        var walletDto = wallets.Data.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == walletId);
        Assert.Equal(1_500_000m, walletDto.GetProperty("balance").GetDecimal());

        var update = Call("templates.update", new
        {
            id = templateId,
            name = "Tiền nhà (mới)",
            type = 2,
            walletId,
            categoryId = expenseId,
            amount = 4_000_000m,
            note = "Chuyển khoản chủ nhà",
            dayOfMonth = 28
        });
        Assert.True(update.Ok, string.Join("; ", update.Errors));

        var delete = Call("templates.delete", new { id = templateId });
        Assert.True(delete.Ok);
        Assert.Empty(Call("templates.list").Data.EnumerateArray());
    }

    [Fact]
    public void LedgerLock_BlocksMutationsInLockedMonth_UnlessAdjustmentFlagged()
    {
        var (walletId, expenseId, _) = SeedFinance();
        var now = DateTime.Now;
        var lockedMonth = now.ToString("yyyy-MM");

        var initial = Call("transactions.create", new
        {
            walletId,
            categoryId = expenseId,
            amount = 100_000m,
            type = 2,
            transactionDate = now
        });
        Assert.True(initial.Ok, string.Join("; ", initial.Errors));
        var initialId = IdOf(initial.Data);

        var future = Call("ledger.setlock", new { lockedMonth = "2099-01" });
        Assert.False(future.Ok);
        Assert.Contains(future.Errors, error => error.Contains("tương lai", StringComparison.Ordinal));

        var badFormat = Call("ledger.setlock", new { lockedMonth = "thang-12" });
        Assert.False(badFormat.Ok);
        Assert.Contains(badFormat.Errors, error => error.Contains("yyyy-MM", StringComparison.Ordinal));

        var locked = Call("ledger.setlock", new { lockedMonth });
        Assert.True(locked.Ok, string.Join("; ", locked.Errors));
        Assert.Equal(lockedMonth, locked.Data.GetString());

        var state = Call("ledger.lockstate");
        Assert.True(state.Ok);
        Assert.Equal(lockedMonth, state.Data.GetProperty("lockedMonth").GetString());
        Assert.True(state.Data.GetProperty("lockedUntil").ValueKind != JsonValueKind.Null);

        var blockedCreate = Call("transactions.create", new
        {
            walletId,
            categoryId = expenseId,
            amount = 50_000m,
            type = 2,
            transactionDate = now
        });
        Assert.False(blockedCreate.Ok);
        Assert.Contains(blockedCreate.Errors, error => error.Contains("chốt sổ", StringComparison.Ordinal));

        var adjustmentCreate = Call("transactions.create", new
        {
            walletId,
            categoryId = expenseId,
            amount = 50_000m,
            type = 2,
            transactionDate = now,
            isAdjustment = true
        });
        Assert.True(adjustmentCreate.Ok, string.Join("; ", adjustmentCreate.Errors));
        var adjustmentId = IdOf(adjustmentCreate.Data);

        var blockedUpdate = Call("transactions.update", new
        {
            id = initialId,
            walletId,
            categoryId = expenseId,
            amount = 120_000m,
            type = 2,
            transactionDate = now,
            note = "Sửa trong tháng chốt"
        });
        Assert.False(blockedUpdate.Ok);
        Assert.Contains(blockedUpdate.Errors, error => error.Contains("chốt sổ", StringComparison.Ordinal));

        var adjustmentUpdate = Call("transactions.update", new
        {
            id = initialId,
            walletId,
            categoryId = expenseId,
            amount = 120_000m,
            type = 2,
            transactionDate = now,
            note = "Sửa trong tháng chốt",
            isAdjustment = true
        });
        Assert.True(adjustmentUpdate.Ok, string.Join("; ", adjustmentUpdate.Errors));

        var blockedDelete = Call("transactions.delete", new { id = adjustmentId });
        Assert.False(blockedDelete.Ok);
        Assert.Contains(blockedDelete.Errors, error => error.Contains("chốt sổ", StringComparison.Ordinal));

        var transactions = Call("transactions.list", new { year = now.Year, month = now.Month });
        Assert.True(transactions.Ok);
        var updated = transactions.Data.EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == initialId);
        Assert.Equal(120_000m, updated.GetProperty("amount").GetDecimal());
        Assert.True(updated.GetProperty("isAdjustment").GetBoolean());

        var unlocked = Call("ledger.setlock", new { lockedMonth = (string?)null });
        Assert.True(unlocked.Ok, string.Join("; ", unlocked.Errors));
        Assert.Equal(JsonValueKind.Null, unlocked.Data.ValueKind);

        var afterUnlock = Call("transactions.create", new
        {
            walletId,
            categoryId = expenseId,
            amount = 10_000m,
            type = 2,
            transactionDate = now
        });
        Assert.True(afterUnlock.Ok, string.Join("; ", afterUnlock.Errors));

        var unlockedDelete = Call("transactions.delete", new { id = adjustmentId });
        Assert.True(unlockedDelete.Ok, string.Join("; ", unlockedDelete.Errors));
    }

    [Fact]
    public void ExportExcel_ProducesOpenableWorkbook()
    {
        var (walletId, expenseCategoryId, _) = SeedFinance();
        var now = DateTime.UtcNow;

        var created = Call("transactions.create", new
        {
            walletId,
            categoryId = expenseCategoryId,
            amount = 1_250_000m,
            type = 2,
            transactionDate = now
        });
        Assert.True(created.Ok, string.Join("; ", created.Errors));

        var export = Call("transactions.exportxlsx", new { year = now.Year, month = now.Month });
        Assert.True(export.Ok, string.Join("; ", export.Errors));

        var fileName = export.Data.GetProperty("fileName").GetString()!;
        Assert.EndsWith(".xlsx", fileName);

        var bytes = Convert.FromBase64String(export.Data.GetProperty("base64").GetString()!);
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);

        using var stream = new MemoryStream(bytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var sheet = archive.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(sheet);

        using var reader = new StreamReader(sheet!.Open());
        var xml = reader.ReadToEnd();
        Assert.Contains("Ăn uống", xml);
        Assert.Contains("1250000", xml);
        Assert.Contains("Tổng chi quy đổi VND trong tháng", xml);
    }
}
