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

public sealed class ChangeVaultPasswordTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _tempDir;
    private readonly ServiceProvider _provider;

    public ChangeVaultPasswordTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pws-rekey-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        var databasePath = Path.Combine(_tempDir, "workspace.db");

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(databasePath);
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        db.SystemSettings.Add(new SystemSetting
        {
            Key = "VaultRootPath",
            Value = Path.Combine(_tempDir, "vault")
        });
        db.SaveChanges();
    }

    public void Dispose()
    {
        _provider.Dispose();
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Bỏ qua lỗi dọn dẹp file tạm trên Windows
        }
    }

    [Fact]
    public void ChangeMasterPassword_ReencryptsDocuments_AndRejectsOldPassword()
    {
        var oldPwd = "OldSecret123!";
        var newPwd = "NewSecret456@";
        var content = Convert.ToBase64String(Encoding.UTF8.GetBytes("Tài liệu mật cần mã hóa lại"));

        var setup = Send("vault.setuppassword", new { password = oldPwd });
        Assert.True(setup.Success);

        var imported = Send("vault.import", new
        {
            fileName = "secret.txt",
            contentBase64 = content,
            password = oldPwd,
            title = "Hợp đồng"
        });
        Assert.True(imported.Success);
        var docId = imported.Data.GetGuid();

        var wrongCurrent = Send("vault.changepassword", new
        {
            currentPassword = "WrongPassword!",
            newPassword = newPwd
        });
        Assert.False(wrongCurrent.Success);

        var changed = Send("vault.changepassword", new
        {
            currentPassword = oldPwd,
            newPassword = newPwd
        });
        Assert.True(changed.Success);
        Assert.Equal(1, changed.Data.GetInt32());

        var unlockOld = Send("vault.unlock", new { password = oldPwd });
        Assert.False(unlockOld.Success);

        var unlockNew = Send("vault.unlock", new { password = newPwd });
        Assert.True(unlockNew.Success);

        var exportedNew = Send("vault.export", new { id = docId, password = newPwd });
        Assert.True(exportedNew.Success);
        var exportedBase64 = exportedNew.Data.GetProperty("contentBase64").GetString();
        Assert.Equal(content, exportedBase64);
    }

    private (bool Success, JsonElement Data, string[] Errors) Send(string action, object payload)
    {
        var requestJson = JsonSerializer.Serialize(new
        {
            requestId = Guid.NewGuid().ToString("N"),
            action,
            payload
        }, JsonOptions);

        var raw = WebMessageRouter.Handle(requestJson, _provider);
        using var doc = JsonDocument.Parse(raw);
        var root = doc.RootElement;
        var success = root.GetProperty("success").GetBoolean();
        var data = root.TryGetProperty("data", out var dataElement) ? dataElement.Clone() : default;
        var errors = root.GetProperty("errors").EnumerateArray().Select(e => e.GetString() ?? "").ToArray();
        return (success, data, errors);
    }
}
