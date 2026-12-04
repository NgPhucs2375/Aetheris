using PersonalWorkspace.Domain.Common;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Domain.Entities;

public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public decimal? MonthlyLimit { get; set; }
    public string? ColorHex { get; set; }
}
