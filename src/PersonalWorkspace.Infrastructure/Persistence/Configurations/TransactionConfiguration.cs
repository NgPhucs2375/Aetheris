using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Infrastructure.Persistence.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");
        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.Amount).HasPrecision(18, 2);
        builder.Property(transaction => transaction.TransactionDate).IsRequired();
        builder.Property(transaction => transaction.Note).HasMaxLength(1000);
        builder.Property(transaction => transaction.Unit);
        builder.Property(transaction => transaction.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(transaction => transaction.CreatedAt).IsRequired();

        builder.HasOne(transaction => transaction.Wallet)
            .WithMany()
            .HasForeignKey(transaction => transaction.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.Category)
            .WithMany()
            .HasForeignKey(transaction => transaction.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.AttachmentDoc)
            .WithMany()
            .HasForeignKey(transaction => transaction.AttachmentDocId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(transaction => new { transaction.IsDeleted, transaction.TransactionDate });
        builder.HasIndex(transaction => new { transaction.IsDeleted, transaction.IsRecurring, transaction.NextDueDate });
    }
}