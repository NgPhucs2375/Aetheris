using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PersonalWorkspace.Domain.Entities;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Infrastructure.Persistence.Configurations;

public sealed class ScheduleTaskConfiguration : IEntityTypeConfiguration<ScheduleTask>
{
    public void Configure(EntityTypeBuilder<ScheduleTask> builder)
    {
        builder.ToTable("ScheduleTasks");
        builder.HasKey(task => task.Id);

        builder.Property(task => task.Title).IsRequired().HasMaxLength(200);
        builder.Property(task => task.Description).HasMaxLength(4000);
        builder.Property(task => task.Priority).IsRequired();
        builder.Property(task => task.EstimatedMinutes).IsRequired();
        builder.Property(task => task.Status).IsRequired().HasDefaultValue(TaskStatus.Backlog);
        builder.Property(task => task.Tags).HasMaxLength(500);
        builder.Property(task => task.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(task => task.CreatedAt).IsRequired();

        builder.HasOne(task => task.Parent)
            .WithMany(task => task.Subtasks)
            .HasForeignKey(task => task.ParentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(task => task.Document)
            .WithMany()
            .HasForeignKey(task => task.DocumentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(task => new { task.IsDeleted, task.Status });
        builder.HasIndex(task => new { task.ScheduledStart, task.ScheduledEnd });
        builder.HasIndex(task => task.DueDate);
    }
}