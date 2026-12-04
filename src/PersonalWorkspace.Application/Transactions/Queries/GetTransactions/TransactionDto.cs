using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Transactions.Queries.GetTransactions;

public sealed record TransactionDto(
    Guid Id,
    Guid CategoryId,
    decimal Amount,
    TransactionType Type,
    DateTime TransactionDate,
    string? Note,
    string WalletName,
    string CategoryName,
    string? CategoryColorHex);
