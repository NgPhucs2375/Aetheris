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

public sealed class VaultRootPathTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _tempDir;
    private readonly ServiceProvider _provider;

    public VaultRootPathTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pws-vaultroot-" + Guid.NewGuid().ToString("N"));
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
            Value = Path.Combine(_tempDir, "vault-a")
        });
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

    [Fact]
    public void VaultRootUpdate_RejectsRelativePath_AndMigratesFilesAndReadsFromNewRoot()
    {
        var relative = Call("settings.vaultroot.update", new { path = "vault-b", migrateExisting = true });
        Assert.False(relative.Ok);
        Assert.Contains(relative.Errors, error => error.Contains("tuyệt đối"));

        var imported = Call("vault.import", new
        {
            fileName = "hop-dong.txt",
            contentBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes("Noi dung hop dong")),
            password = "master123",
            title = "Hợp đồng",
            contentType = "text/plain"
        });
        Assert.True(imported.Ok, string.Join("; ", imported.Errors));
        var documentId = imported.Data.GetGuid();

        var vaultA = Path.Combine(_tempDir, "vault-a");
        Assert.Single(Directory.GetFiles(vaultA, "*.vault"));

        var vaultB = Path.Combine(_tempDir, "vault-b");
        var update = Call("settings.vaultroot.update", new { path = vaultB, migrateExisting = true });
        Assert.True(update.Ok, string.Join("; ", update.Errors));
        Assert.Equal(vaultB, update.Data.GetProperty("vaultRootPath").GetString());
        Assert.Equal(1, update.Data.GetProperty("migratedFiles").GetInt32());

        Assert.Single(Directory.GetFiles(vaultB, "*.vault"));
        Assert.Empty(Directory.GetFiles(vaultA, "*.vault"));

        var settings = Call("settings.get");
        Assert.True(settings.Ok, string.Join("; ", settings.Errors));
        Assert.Equal(vaultB, settings.Data.GetProperty("vaultRootPath").GetString());
        Assert.Equal(10, settings.Data.GetProperty("vaultAutoLockMinutes").GetInt32());

        var updateLock = Call("settings.vaultautolock.update", new { minutes = 5 });
        Assert.True(updateLock.Ok, string.Join("; ", updateLock.Errors));

        var afterLock = Call("settings.get");
        Assert.Equal(5, afterLock.Data.GetProperty("vaultAutoLockMinutes").GetInt32());

        var invalidLock = Call("settings.vaultautolock.update", new { minutes = 0 });
        Assert.False(invalidLock.Ok);
        Assert.Contains(invalidLock.Errors, error => error.Contains("1 đến 120"));

        var preview = Call("vault.preview", new { id = documentId, password = "master123" });
        Assert.True(preview.Ok, string.Join("; ", preview.Errors));
        Assert.Equal(
            "Noi dung hop dong",
            Encoding.UTF8.GetString(Convert.FromBase64String(preview.Data.GetProperty("base64").GetString()!)));
    }
}
