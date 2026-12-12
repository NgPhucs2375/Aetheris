using PersonalWorkspace.Domain.Common;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Domain.Entities;
// Giao dịch
public class Transaction : BaseEntity
{
    public Guid WalletId { get; set; }
    public Guid CategoryId { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public DateTime TransactionDate { get; set; }
    public string? Note { get; set; }
    public Guid? AttachmentDocId { get; set; }
    public bool IsRecurring { get; set; }
    public RecurrenceUnit? Unit { get; set; }
    public int? RecurrenceInterval { get; set; }
    public DateTime? NextDueDate { get; set; }
    public bool IsAdjustment { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public Wallet? Wallet { get; set; }
    public Category? Category { get; set; }
    public VaultDocument? AttachmentDoc { get; set; }
}
