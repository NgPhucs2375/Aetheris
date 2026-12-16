using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Infrastructure.Persistence.Configurations;

public sealed class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.ToTable("Goals");
        builder.HasKey(goal => goal.Id);

        builder.Property(goal => goal.Name).IsRequired().HasMaxLength(200);
        builder.Property(goal => goal.TargetAmount).HasPrecision(18, 2);
        builder.Property(goal => goal.CurrentAmount).HasPrecision(18, 2);
        builder.Property(goal => goal.CreatedAt).IsRequired();

        builder.HasIndex(goal => goal.Name).IsUnique();
        builder.HasIndex(goal => goal.Deadline);
    }
}