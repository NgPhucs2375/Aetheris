using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Dashboard.Queries.GetDashboardSummary;

public sealed record BudgetAlertDto(Guid CategoryId, string Name, decimal Limit, decimal Spent, BudgetState Status);

public sealed record DashboardSummaryDto(
    decimal MonthIncome,
    decimal MonthExpense,
    decimal WalletTotal,
    decimal WalletTotalVnd,
    int VaultCount,
    int ActiveTaskCount,
    IReadOnlyList<BudgetAlertDto> BudgetAlerts);
