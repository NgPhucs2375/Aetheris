namespace PersonalWorkspace.Application.DTOs;

public sealed record CurrencyBalanceDto(
    string Currency,
    decimal TotalBalance,
    int ActiveWalletCount);

public sealed record WalletMonthlyStatDto(
    Guid WalletId,
    string WalletName,
    string Currency,
    decimal CurrentBalance,
    bool IsArchived,
    decimal MonthlyIncome,
    decimal MonthlyExpense,
    decimal NetChange);

public sealed record WalletOverviewDto(
    int Year,
    int Month,
    IReadOnlyList<CurrencyBalanceDto> BalancesByCurrency,
    IReadOnlyList<WalletMonthlyStatDto> Wallets);