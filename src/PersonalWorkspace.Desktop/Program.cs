using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application;
using PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;
using PersonalWorkspace.Application.Scheduling.Commands.PreviewSchedule;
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

        // Desktop app không chạy nền 24/7 — xếp lịch tự động cho backlog mỗi lần mở app.
        try
        {
            using var schedulingScope = provider.CreateScope();
            var mediator = schedulingScope.ServiceProvider.GetRequiredService<IMediator>();
            var preview = mediator.Send(new PreviewScheduleQuery()).GetAwaiter().GetResult();
            if (preview.Assignments.Count > 0)
            {
                mediator.Send(new ApplyScheduleCommand(preview.Assignments)).GetAwaiter().GetResult();
            }
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Bỏ qua xếp lịch tự động khi khởi động: {exception.Message}");
        }

        var devUrl = Environment.GetEnvironmentVariable("PHOTINO_DEV_URL");
        string contentLocation;
        if (!string.IsNullOrWhiteSpace(devUrl)
            && Uri.TryCreate(devUrl, UriKind.Absolute, out var parsedDevUri)
            && (parsedDevUri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || parsedDevUri.Host.Equals("127.0.0.1", StringComparison.Ordinal)))
        {
            contentLocation = devUrl;
        }
        else
        {
            contentLocation = Path.Combine(AppContext.BaseDirectory, "ui", "index.html");
        }

        var window = new PhotinoWindow()
            .SetTitle("Aetheris — Local-first Personal Workspace")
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
