using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.DTOs;

public sealed record CategorySpendingDto(
    Guid CategoryId,
    string CategoryName,
    string? ColorHex,
    decimal? MonthlyLimit,
    decimal ActualSpent,
    decimal? Remaining,
    decimal? UsagePercent,
    BudgetState Status,
    bool ShouldEscalateAlert);