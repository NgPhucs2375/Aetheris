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
    string? Note) : IRequest<Unit>;

public sealed record DeleteTransactionCommand(Guid Id) : IRequest<Unit>;
