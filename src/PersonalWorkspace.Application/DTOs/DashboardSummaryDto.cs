using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.DTOs;

public sealed record BudgetAlertDto(
    Guid CategoryId,
    string Name,
    decimal Limit,
    decimal Spent,
    decimal RatioPercent,
    BudgetState Status);

public sealed record DashboardSummaryDto(
    decimal MonthIncome,
    decimal MonthExpense,
    decimal MonthNetCashflow,
    decimal WalletTotal,
    decimal WalletTotalVnd,
    int VaultCount,
    int ActiveTaskCount,
    int OverdueTaskCount,
    int ActiveGoalCount,
    decimal OverallGoalProgressPercent,
    IReadOnlyList<BudgetAlertDto> BudgetAlerts);