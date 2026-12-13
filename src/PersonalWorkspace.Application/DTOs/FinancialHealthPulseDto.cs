namespace PersonalWorkspace.Application.DTOs;

public sealed record TopCategorySpendDto(
    Guid CategoryId,
    string CategoryName,
    string? ColorHex,
    decimal SpentVnd,
    decimal SharePercent);

public sealed record FinancialHealthPulseDto(
    int Year,
    int Month,
    decimal SavingsRatePercent,
    decimal DailyAverageExpenseVnd,
    decimal ProjectedMonthExpenseVnd,
    IReadOnlyList<TopCategorySpendDto> TopExpenseCategories);