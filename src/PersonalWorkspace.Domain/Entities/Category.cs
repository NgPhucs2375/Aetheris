using PersonalWorkspace.Domain.Common;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Domain.Entities;
// Danh mục
public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public decimal? MonthlyLimit { get; set; }
    public string? ColorHex { get; set; }
}
