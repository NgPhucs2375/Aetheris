using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Transactions.Commands.UpdateTransaction;

public sealed record UpdateTransactionCommand(
    Guid Id,
    Guid WalletId,
    Guid CategoryId,
    decimal Amount,
    TransactionType Type,
    DateTime? TransactionDate,
    string? Note,
    Guid? AttachmentDocId = null,
    bool IsRecurring = false,
    string? RecurrenceUnit = null,
    int? RecurrenceInterval = null,
    DateTime? NextDueDate = null,
    bool IsAdjustment = false) : IRequest<Unit>;

public sealed record DeleteTransactionCommand(Guid Id) : IRequest<Unit>;
