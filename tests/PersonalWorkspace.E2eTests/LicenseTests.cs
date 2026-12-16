using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application;
using PersonalWorkspace.Desktop;
using PersonalWorkspace.Infrastructure;
using PersonalWorkspace.Infrastructure.Persistence;

namespace PersonalWorkspace.E2eTests;

public sealed class LicenseTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _tempDir;
    private readonly ServiceProvider _provider;

    public LicenseTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pws-license-" + Guid.NewGuid().ToString("N"));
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
    public void License_DefaultStartsTrial_AndRejectsForgedKey()
    {
        var initial = Send("license.status", new { });
        Assert.True(initial.Success);
        Assert.False(initial.Data.GetProperty("isLicensed").GetBoolean());
        Assert.True(initial.Data.GetProperty("isTrialActive").GetBoolean());
        Assert.InRange(initial.Data.GetProperty("trialDaysRemaining").GetInt32(), 13, 14);

        var forged = Send("license.activate", new { licenseKey = "AETH-ZmFrZQ.ZmFrZQ" });
        Assert.False(forged.Success);

        var deactivated = Send("license.deactivate", new { });
        Assert.True(deactivated.Success);
        Assert.False(deactivated.Data.GetProperty("isLicensed").GetBoolean());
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
