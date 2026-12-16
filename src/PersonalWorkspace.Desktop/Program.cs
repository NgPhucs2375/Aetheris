using System.Runtime.InteropServices;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application;
using PersonalWorkspace.Application.Dashboard.Commands.InitializeDashboardSession;
using PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;
using PersonalWorkspace.Application.Scheduling.Queries.PreviewSchedule;
using PersonalWorkspace.Infrastructure;
using PersonalWorkspace.Infrastructure.Persistence;
using Photino.NET;

namespace PersonalWorkspace.Desktop;

internal static class Program
{
    private const uint DwmwaUseImmersiveDarkModeWin10 = 19;
    private const uint DwmwaBorderColor = 34;
    private const uint DwmwaCaptionColor = 35;
    private const uint DwmwaTextColor = 36;

    [STAThread]
    private static void Main()
    {
        AppLogger.CleanupOldLogs();
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                AppLogger.Error("Unhandled AppDomain exception", ex);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            AppLogger.Error("Unobserved task exception", args.Exception);
        };

        var databasePath = ResolveDatabasePath();
        AppLogger.Info($"Starting Aetheris. Database: {databasePath}");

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

        // Khởi tạo phiên làm việc (đánh dấu quá hạn) & xếp lịch tự động cho backlog mỗi lần mở app.
        try
        {
            using var startupScope = provider.CreateScope();
            var mediator = startupScope.ServiceProvider.GetRequiredService<IMediator>();
            mediator.Send(new InitializeDashboardSessionCommand()).GetAwaiter().GetResult();

            var preview = mediator.Send(new PreviewScheduleQuery()).GetAwaiter().GetResult();
            if (preview.Assignments.Count > 0)
            {
                mediator.Send(new ApplyScheduleCommand(preview.Assignments)).GetAwaiter().GetResult();
            }
        }
        catch (Exception exception)
        {
            AppLogger.Error("Startup background initialization skipped", exception);
            Console.WriteLine($"Bỏ qua khởi tạo tác vụ nền khi mở app: {exception.Message}");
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
                if (sender is not PhotinoWindow activeWindow) return;
                var response = WebMessageRouter.Handle(message, provider, activeWindow);
                activeWindow.SendWebMessage(response);
            })
            .Load(contentLocation);

        window.WindowCreatedHandler = (_, _) => SetWindowChromeColors(window);

        using var reminderService = new ReminderService(window, provider);
        reminderService.Start();

        window.WaitForClose();
    }

    private static string ResolveDatabasePath()
    {
        var envPath = Environment.GetEnvironmentVariable("AETHERIS_DB_PATH");
        if (!string.IsNullOrWhiteSpace(envPath))
        {
            var fullEnvPath = Path.GetFullPath(envPath);
            var envDir = Path.GetDirectoryName(fullEnvPath);
            if (!string.IsNullOrEmpty(envDir))
            {
                Directory.CreateDirectory(envDir);
            }
            return fullEnvPath;
        }

        // Giữ tương thích bản portable: nếu có portable.flag hoặc đã tồn tại workspace.db cạnh .exe.
        var portableFlagPath = Path.Combine(AppContext.BaseDirectory, "portable.flag");
        var localDbPath = Path.Combine(AppContext.BaseDirectory, "workspace.db");
        if (File.Exists(portableFlagPath) || File.Exists(localDbPath))
        {
            return localDbPath;
        }

        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Aetheris");
        Directory.CreateDirectory(appDataDir);
        return Path.Combine(appDataDir, "workspace.db");
    }

    private static void SetWindowChromeColors(PhotinoWindow window)
    {
        if (!PhotinoWindow.IsWindowsPlatform)
        {
            return;
        }

        var windowHandle = window.WindowHandle;
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            SetDwmColor(windowHandle, DwmwaCaptionColor, 0x00FCFAF8);
            SetDwmColor(windowHandle, DwmwaBorderColor, 0x00FCFAF8);
            SetDwmColor(windowHandle, DwmwaTextColor, 0x002A170F);
        }
        else if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18985))
        {
            SetDwmColor(windowHandle, DwmwaUseImmersiveDarkModeWin10, 0);
        }
    }

    private static void SetDwmColor(IntPtr windowHandle, uint attribute, uint color)
    {
        var result = DwmSetWindowAttribute(
            windowHandle,
            attribute,
            ref color,
            (uint)sizeof(uint));
        if (result < 0)
        {
            Marshal.ThrowExceptionForHR(result);
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr windowHandle,
        uint attribute,
        ref uint attributeValue,
        uint attributeSize);
}