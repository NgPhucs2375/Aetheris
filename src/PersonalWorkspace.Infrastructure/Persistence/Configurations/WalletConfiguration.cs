using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Infrastructure.Persistence.Configurations;

public sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("Wallets");
        builder.HasKey(wallet => wallet.Id);
        builder.Property(wallet => wallet.Name).IsRequired().HasMaxLength(100);
        builder.Property(wallet => wallet.Balance).HasPrecision(18, 2);
        builder.Property(wallet => wallet.Currency).IsRequired().HasMaxLength(8).HasDefaultValue("VND");
        builder.Property(wallet => wallet.IsArchived).HasDefaultValue(false);
    }
}
