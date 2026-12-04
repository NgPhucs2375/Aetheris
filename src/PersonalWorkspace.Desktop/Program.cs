using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application;
using PersonalWorkspace.Infrastructure;
using PersonalWorkspace.Infrastructure.Persistence;
using Photino.NET;

namespace PersonalWorkspace.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var databasePath = Path.Combine(AppContext.BaseDirectory, "workspace.db");

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(databasePath);
        using var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Database.Migrate();
            dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
            CategorySeeder.SeedIfEmpty(dbContext);
        }

        var contentLocation = Environment.GetEnvironmentVariable("PHOTINO_DEV_URL")
            ?? Path.Combine(AppContext.BaseDirectory, "ui", "index.html");

        var window = new PhotinoWindow()
            .SetTitle("Personal Workspace")
            .SetUseOsDefaultSize(false)
            .SetSize(1280, 800)
            .Center()
            .SetNotificationsEnabled(true)
            .RegisterWebMessageReceivedHandler((sender, message) =>
            {
                if (sender is not PhotinoWindow window) return;
                var response = WebMessageRouter.Handle(message, provider, window);
                window.SendWebMessage(response);
            })
            .Load(contentLocation);

        using var reminderService = new ReminderService(window, provider);
        reminderService.Start();

        window.WaitForClose();
    }
}
