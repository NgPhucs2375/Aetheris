// LedgerMonthlySummaryDto.cs
namespace PersonalWorkspace.Application.DTOs;

public sealed record LedgerMonthlySummaryDto(
    int Year,
    int Month,
    bool IsLocked,
    int TotalTransactions,
    int AdjustmentCount,
    decimal TotalIncomeVnd,
    decimal TotalExpenseVnd,
    decimal NetCashflowVnd);