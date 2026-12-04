using PersonalWorkspace.Domain.Common;

namespace PersonalWorkspace.Domain.Entities;

public class Wallet : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Currency { get; set; } = "VND";
    public bool IsArchived { get; set; }
}
