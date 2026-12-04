using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;

public sealed record CreateTransactionCommand(
    Guid WalletId,
    Guid CategoryId,
    decimal Amount,
    TransactionType Type,
    DateTime? TransactionDate,
    string? Note) : IRequest<CreateTransactionResult>;

public sealed record CreateTransactionResult(Guid Id, decimal WalletBalance, BudgetState? BudgetStatus);
