using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;

public sealed record CreateTransactionCommand(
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
    bool IsAdjustment = false) : IRequest<CreateTransactionResult>;

public sealed record CreateTransactionResult(Guid Id, decimal WalletBalance, BudgetState? BudgetStatus);
