using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Transactions.Queries.GetTransactions;

public sealed record TransactionDto(
    Guid Id,
    Guid WalletId,
    Guid CategoryId,
    decimal Amount,
    TransactionType Type,
    DateTime TransactionDate,
    string? Note,
    string WalletName,
    string CategoryName,
    string? CategoryColorHex,
    Guid? AttachmentDocId,
    string? DocumentTitle,
    bool IsRecurring,
    string? RecurrenceUnit,
    int? RecurrenceInterval,
    DateTime? NextDueDate,
    bool IsAdjustment);
