// LedgerTemplateConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Infrastructure.Persistence.Configurations;

public sealed class LedgerTemplateConfiguration : IEntityTypeConfiguration<LedgerTemplate>
{
    public void Configure(EntityTypeBuilder<LedgerTemplate> builder)
    {
        builder.ToTable("LedgerTemplates");
        builder.HasKey(template => template.Id);

        builder.Property(template => template.Name).IsRequired().HasMaxLength(200);
        builder.Property(template => template.Amount).HasPrecision(18, 2);
        builder.Property(template => template.Note).HasMaxLength(1000);
        builder.Property(template => template.DayOfMonth).IsRequired();
        builder.Property(template => template.CreatedAt).IsRequired();

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(template => template.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(template => template.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}