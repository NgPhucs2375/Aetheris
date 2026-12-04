using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Categories.Queries.GetCategories;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    TransactionType Type,
    decimal? MonthlyLimit,
    string? ColorHex);
