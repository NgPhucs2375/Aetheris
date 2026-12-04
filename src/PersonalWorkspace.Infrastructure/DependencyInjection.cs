using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Infrastructure.Backup;
using PersonalWorkspace.Infrastructure.Native;
using PersonalWorkspace.Infrastructure.Persistence;
namespace PersonalWorkspace.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string databasePath)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        services.AddSingleton<IVaultCryptoService, VaultCryptoService>();
        services.AddSingleton<ISchedulerService, SchedulerService>();
        services.AddSingleton<IBackupService>(new BackupService(databasePath));

        return services;
    }
}
