using PersonalWorkspace.Domain.Common;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Domain.Entities;
// Mẫu sổ cái
public class LedgerTemplate : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public Guid WalletId { get; set; }
    public Guid CategoryId { get; set; }
    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public int DayOfMonth { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
