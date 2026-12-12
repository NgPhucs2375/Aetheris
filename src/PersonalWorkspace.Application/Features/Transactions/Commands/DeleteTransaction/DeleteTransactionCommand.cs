// DeleteTransactionCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Transactions.Commands.DeleteTransaction;

public sealed record DeleteTransactionCommand(Guid Id) : IRequest<Unit>;

public sealed class DeleteTransactionCommandHandler : IRequestHandler<DeleteTransactionCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteTransactionCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteTransactionCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _context.Transactions.FindAsync([request.Id], cancellationToken)
                          ?? throw new BusinessRuleException(
                              DomainErrorCode.EntityNotFound,
                              "Giao dịch không tồn tại.");

        if (transaction.IsDeleted)
        {
            return Unit.Value;
        }

        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        if (lockedThrough is not null && transaction.TransactionDate <= lockedThrough)
        {
            throw new BusinessRuleException(
                DomainErrorCode.LedgerMonthLocked,
                "Giao dịch thuộc kỳ sổ cái đã chốt sổ, không thể xóa.");
        }

        var wallet = await _context.Wallets.FindAsync([transaction.WalletId], cancellationToken)
                     ?? throw new BusinessRuleException(
                         DomainErrorCode.EntityNotFound,
                         "Ví liên quan đến giao dịch không tồn tại.");

        if (wallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Ví đang lưu trữ, không thể xóa giao dịch làm thay đổi số dư ví.");
        }

        var nextBalance = wallet.Balance + (transaction.Type == TransactionType.Income
            ? -transaction.Amount
            : transaction.Amount);

        if (nextBalance < 0m)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InsufficientBalance,
                "Không thể xóa khoản thu này vì số dư hiện tại của ví không đủ để hoàn lại.");
        }

        wallet.Balance = nextBalance;
        transaction.IsDeleted = true;
        transaction.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}