using PersonalWorkspace.Domain.Common;
using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Domain.Entities;

public class ScheduleTask : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskPriority Priority { get; set; }
    public int EstimatedMinutes { get; set; }
    public DateTime? ScheduledStart { get; set; }
    public DateTime? ScheduledEnd { get; set; }
    public DateTime? DueDate { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.Backlog;
    public string? Tags { get; set; }
    public Guid? ParentId { get; set; }
    public Guid? DocumentId { get; set; }
    public int? RemindMinutesBefore { get; set; }

    public ScheduleTask? Parent { get; set; }
    public VaultDocument? Document { get; set; }
    public ICollection<ScheduleTask> Subtasks { get; set; } = [];
}
