using PersonalWorkspace.Domain.Common;

namespace PersonalWorkspace.Domain.Entities;
// Tài chính [Ví tiền]
public class Wallet : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Currency { get; set; } = "VND";
    public bool IsArchived { get; set; }
    public uint RowVersion { get; set; }
}
