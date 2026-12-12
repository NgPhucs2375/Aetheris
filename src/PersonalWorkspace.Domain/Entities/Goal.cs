using PersonalWorkspace.Domain.Common;

namespace PersonalWorkspace.Domain.Entities;
// Mục tiêu
public class Goal : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public decimal CurrentAmount { get; set; }
    public uint RowVersion { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
