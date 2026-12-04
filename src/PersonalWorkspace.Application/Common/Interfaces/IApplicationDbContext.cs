using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Wallet> Wallets { get; }
    DbSet<Category> Categories { get; }
    DbSet<Transaction> Transactions { get; }
    DbSet<VaultDocument> VaultDocuments { get; }
    DbSet<ScheduleTask> ScheduleTasks { get; }
    DbSet<SystemSetting> SystemSettings { get; }
    DbSet<Goal> Goals { get; }
    DbSet<LedgerTemplate> LedgerTemplates { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
