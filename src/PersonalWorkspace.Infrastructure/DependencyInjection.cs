using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Infrastructure.Backup;
using PersonalWorkspace.Infrastructure.Licensing;
using PersonalWorkspace.Infrastructure.Native;
using PersonalWorkspace.Infrastructure.Persistence;

namespace PersonalWorkspace.Infrastructure;

public static class DependencyInjection
{
    private static readonly SqlitePragmaInterceptor PragmaInterceptor = new();

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        var dbDirectory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(dbDirectory))
        {
            Directory.CreateDirectory(dbDirectory);
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options
                .UseSqlite($"Data Source={databasePath}")
                .AddInterceptors(PragmaInterceptor));

        services.AddScoped<IApplicationDbContext>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<ILicenseService, LicenseService>();

        services.AddSingleton<IVaultCryptoService, VaultCryptoService>();
        services.AddSingleton<ISchedulerService, SchedulerService>();
        services.AddSingleton<IBackupService>(_ => new BackupService(databasePath));

        return services;
    }
}