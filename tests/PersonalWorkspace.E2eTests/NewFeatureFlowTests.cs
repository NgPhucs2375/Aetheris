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

public sealed class NewFeatureFlowTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _tempDir;
    private readonly ServiceProvider _provider;

    public NewFeatureFlowTests()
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

    [Fact]
    public void FullFlow_CoversRecurringGoalsVaultSessionLinksAndScheduleGuards()
    {
        // ---- ping ----
        var ping = Call("system.ping");
        Assert.True(ping.Ok);
        Assert.False(string.IsNullOrWhiteSpace(ping.Data.GetProperty("version").GetString()));

        // ---- wallets / categories ----
        var wallet = Call("wallets.create", new { name = "Ví chính", balance = 5_000_000m, currency = "VND" });
        Assert.True(wallet.Ok);
        var walletId = IdOf(wallet.Data);

        var category = Call("categories.create", new
        {
            name = "Ăn uống",
            type = 2,
            monthlyLimit = (decimal?)null,
            colorHex = "#FF6B6B"
        });
        Assert.True(category.Ok);
        var categoryId = IdOf(category.Data);

        // ---- recurring transaction + upcoming expansion ----
        var now = DateTime.UtcNow;
        var recurring = Call("transactions.create", new
        {
            walletId,
            categoryId,
            amount = 1_500_000m,
            type = 2,
            transactionDate = now,
            note = "Tiền nhà",
            isRecurring = true,
            recurrenceUnit = "monthly",
            recurrenceInterval = 1
        });
        Assert.True(recurring.Ok, string.Join("; ", recurring.Errors));

        var list = Call("transactions.list", new { year = now.Year, month = now.Month });
        Assert.True(list.Ok);
        var created = list.Data.EnumerateArray()
            .First(item => item.GetProperty("note").GetString() == "Tiền nhà");
        Assert.True(created.GetProperty("isRecurring").GetBoolean());
        Assert.Equal("monthly", created.GetProperty("recurrenceUnit").GetString());
        Assert.True(created.GetProperty("nextDueDate").ValueKind != JsonValueKind.Null);

        var upcoming = Call("transactions.upcoming", new { days = 60 });
        Assert.True(upcoming.Ok);
        Assert.Contains(upcoming.Data.EnumerateArray(),
            item => item.GetProperty("note").GetString() == "Tiền nhà");

        // ---- goals CRUD + validation ----
        var goal = Call("goals.create", new
        {
            name = "Mua laptop",
            targetAmount = 20_000_000m,
            currentAmount = 5_000_000m,
            deadline = (DateTime?)null
        });
        Assert.True(goal.Ok, string.Join("; ", goal.Errors));
        var goalId = IdOf(goal.Data);

        var goalList = Call("goals.list");
        Assert.Single(goalList.Data.EnumerateArray());

        var goalUpdate = Call("goals.update", new
        {
            id = goalId,
            name = "Mua laptop",
            targetAmount = 20_000_000m,
            currentAmount = 8_000_000m,
            deadline = (DateTime?)null
        });
        Assert.True(goalUpdate.Ok);

        goalList = Call("goals.list");
        Assert.Equal(8_000_000m, goalList.Data.EnumerateArray().Single().GetProperty("currentAmount").GetDecimal());

        var badGoal = Call("goals.create", new
        {
            name = "Mục tiêu sai",
            targetAmount = 0m,
            currentAmount = 0m,
            deadline = (DateTime?)null
        });
        Assert.False(badGoal.Ok);
        Assert.NotEmpty(badGoal.Errors);

        var goalDelete = Call("goals.delete", new { id = goalId });
        Assert.True(goalDelete.Ok);
        goalList = Call("goals.list");
        Assert.Empty(goalList.Data.EnumerateArray());

        // ---- vault import + session unlock + preview + integrity ----
        var plainText = "Hop dong thue nha 12 trieu";
        var import = Call("vault.import", new
        {
            fileName = "hop-dong.txt",
            contentBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText)),
            password = "master123",
            title = "Hợp đồng thuê nhà",
            tags = "nhà, hợp đồng",
            folder = "Nhà cửa",
            contentType = "text/plain",
            extractedText = "hop dong thue nha"
        });
        Assert.True(import.Ok, string.Join("; ", import.Errors));
        var documentId = IdOf(import.Data);

        var firstUnlock = Call("vault.unlock", new { password = "master123" });
        Assert.True(firstUnlock.Ok);
        Assert.True(firstUnlock.Data.GetProperty("setup").GetBoolean());
        Assert.True(firstUnlock.Data.GetProperty("ok").GetBoolean());

        var wrongUnlock = Call("vault.unlock", new { password = "sai-mat-khau" });
        Assert.False(wrongUnlock.Ok);
        Assert.Contains(wrongUnlock.Errors, error => error.Contains("Sai mật khẩu", StringComparison.Ordinal));

        var reUnlock = Call("vault.unlock", new { password = "master123" });
        Assert.True(reUnlock.Ok);
        Assert.False(reUnlock.Data.GetProperty("setup").GetBoolean());
        Assert.True(reUnlock.Data.GetProperty("ok").GetBoolean());

        var preview = Call("vault.preview", new { id = documentId, password = "master123" });
        Assert.True(preview.Ok, string.Join("; ", preview.Errors));
        Assert.Equal(plainText,
            Encoding.UTF8.GetString(Convert.FromBase64String(preview.Data.GetProperty("base64").GetString()!)));

        var integrity = Call("vault.integrity", new { password = "master123" });
        Assert.True(integrity.Ok);
        Assert.All(integrity.Data.EnumerateArray(), item => Assert.True(item.GetProperty("ok").GetBoolean()));

        var search = Call("vault.search", new { query = "hop dong" });
        Assert.True(search.Ok);
        Assert.Single(search.Data.EnumerateArray());

        // ---- Vault <-> Finance: transaction linked to encrypted document ----
        var linked = Call("transactions.create", new
        {
            walletId,
            categoryId,
            amount = 200_000m,
            type = 2,
            transactionDate = now,
            note = "Phí hợp đồng",
            attachmentDocId = documentId
        });
        Assert.True(linked.Ok);

        list = Call("transactions.list", new { year = now.Year, month = now.Month });
        var linkedItem = list.Data.EnumerateArray()
            .First(item => item.GetProperty("note").GetString() == "Phí hợp đồng");
        Assert.Equal(documentId, linkedItem.GetProperty("attachmentDocId").GetGuid());
        Assert.Equal("Hợp đồng thuê nhà", linkedItem.GetProperty("documentTitle").GetString());

        // ---- Schedule: tags + subtask + document attach + reminder + overlap guard ----
        var parent = Call("tasks.create", new
        {
            title = "Ôn tập kiến trúc phần mềm",
            description = "Đọc đề cương",
            priority = 2,
            estimatedMinutes = 60,
            dueDate = now.AddDays(1),
            tags = "học, ôn thi",
            documentId,
            remindMinutesBefore = 30
        });
        Assert.True(parent.Ok, string.Join("; ", parent.Errors));
        var parentId = IdOf(parent.Data);

        var subtask = Call("tasks.create", new
        {
            title = "Đọc chương 1",
            description = (string?)null,
            priority = 1,
            estimatedMinutes = 30,
            dueDate = now.AddDays(1),
            parentId
        });
        Assert.True(subtask.Ok, string.Join("; ", subtask.Errors));
        var subtaskId = IdOf(subtask.Data);

        var tasks = Call("tasks.list");
        Assert.True(tasks.Ok);
        var parentItem = tasks.Data.EnumerateArray().First(item => item.GetProperty("id").GetGuid() == parentId);
        var subtaskItem = tasks.Data.EnumerateArray().First(item => item.GetProperty("id").GetGuid() == subtaskId);
        Assert.Equal("học,ôn thi", parentItem.GetProperty("tags").GetString());
        Assert.Equal(30, parentItem.GetProperty("remindMinutesBefore").GetInt32());
        Assert.Equal(documentId, parentItem.GetProperty("documentId").GetGuid());
        Assert.Equal("Hợp đồng thuê nhà", parentItem.GetProperty("documentTitle").GetString());
        Assert.Equal(parentId, subtaskItem.GetProperty("parentId").GetGuid());

        var selfParent = Call("tasks.update", new
        {
            id = parentId,
            title = "Ôn tập kiến trúc phần mềm",
            description = "Đọc đề cương",
            priority = 2,
            estimatedMinutes = 60,
            dueDate = now.AddDays(1),
            parentId
        });
        Assert.False(selfParent.Ok);
        Assert.Contains(selfParent.Errors, error => error.Contains("cha của chính nó", StringComparison.Ordinal));

        var meeting = Call("tasks.create", new
        {
            title = "Họp nhóm",
            description = (string?)null,
            priority = 2,
            estimatedMinutes = 60,
            dueDate = now.AddDays(1)
        });
        var meetingId = IdOf(meeting.Data);

        var meetingScheduled = Call("tasks.update", new
        {
            id = meetingId,
            title = "Họp nhóm",
            description = (string?)null,
            priority = 2,
            estimatedMinutes = 60,
            dueDate = now.AddDays(1),
            scheduledStart = now.AddDays(1).Date.AddHours(19),
            scheduledEnd = now.AddDays(1).Date.AddHours(20)
        });
        Assert.True(meetingScheduled.Ok, string.Join("; ", meetingScheduled.Errors));

        var english = Call("tasks.create", new
        {
            title = "Học tiếng Anh",
            description = (string?)null,
            priority = 2,
            estimatedMinutes = 45,
            dueDate = now.AddDays(1)
        });
        var englishId = IdOf(english.Data);

        var overlapping = Call("tasks.update", new
        {
            id = englishId,
            title = "Học tiếng Anh",
            description = (string?)null,
            priority = 2,
            estimatedMinutes = 45,
            dueDate = now.AddDays(1),
            scheduledStart = now.AddDays(1).Date.AddHours(19).AddMinutes(30),
            scheduledEnd = now.AddDays(1).Date.AddHours(20).AddMinutes(30)
        });
        Assert.False(overlapping.Ok);
        Assert.Contains(overlapping.Errors, error => error.Contains("Trùng lịch", StringComparison.Ordinal));

        // ---- secure purge cleanup ----
        var purge = Call("vault.purge", new { id = documentId });
        Assert.True(purge.Ok);
    }
}
