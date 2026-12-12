using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Transactions.Commands.UpdateTransaction;

public sealed class UpdateTransactionCommandHandler : IRequestHandler<UpdateTransactionCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateTransactionCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateTransactionCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _context.Transactions.FindAsync([request.Id], cancellationToken)
                          ?? throw new DomainException("Giao dịch không tồn tại.");

        var oldWallet = await _context.Wallets.FindAsync([transaction.WalletId], cancellationToken)
                        ?? throw new DomainException("Ví cũ không tồn tại.");

        var newWallet = await _context.Wallets.FindAsync([request.WalletId], cancellationToken)
                        ?? throw new DomainException("Ví mới không tồn tại.");
        if (newWallet.IsArchived)
        {
            throw new DomainException("Ví đã lưu trữ, không thể chuyển giao dịch vào ví này.");
        }

        var category = await _context.Categories.FindAsync([request.CategoryId], cancellationToken)
                       ?? throw new DomainException("Danh mục không tồn tại.");

        if (category.Type != request.Type)
        {
            throw new DomainException("Loại giao dịch không khớp với danh mục.");
        }

        if (request.AttachmentDocId is not null
            && await _context.VaultDocuments.FindAsync([request.AttachmentDocId.Value], cancellationToken) is null)
        {
            throw new DomainException("Tài liệu đính kèm không tồn tại.");
        }

        var transactionDate = request.TransactionDate ?? transaction.TransactionDate;
        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        if (lockedThrough is not null
            && (transaction.TransactionDate <= lockedThrough || transactionDate <= lockedThrough)
            && !request.IsAdjustment)
        {
            throw new DomainException(
                "Tháng này đã chốt sổ. Đánh dấu \"Bút toán điều chỉnh\" để sửa giao dịch.");
        }

        Revert(oldWallet, transaction.Amount, transaction.Type);
        var projectedBalance = newWallet.Balance
                               + (request.Type == TransactionType.Income ? request.Amount : -request.Amount);
        if (projectedBalance < 0)
        {
            Apply(oldWallet, transaction.Amount, transaction.Type);
            throw new DomainException(
                $"Số dư ví không đủ để chi {request.Amount:N0}. Số dư hiện tại: {newWallet.Balance:N0}.");
        }
        Apply(newWallet, request.Amount, request.Type);

        transaction.WalletId = request.WalletId;
        transaction.CategoryId = request.CategoryId;
        transaction.Amount = request.Amount;
        transaction.Type = request.Type;
        transaction.TransactionDate = transactionDate;
        transaction.Note = request.Note;
        transaction.AttachmentDocId = request.AttachmentDocId;
        transaction.IsAdjustment = transaction.IsAdjustment || request.IsAdjustment;
        transaction.IsRecurring = request.IsRecurring;
        transaction.RecurrenceUnit = request.IsRecurring ? request.RecurrenceUnit : null;
        transaction.RecurrenceInterval = request.IsRecurring ? request.RecurrenceInterval ?? 1 : null;
        transaction.NextDueDate = request.IsRecurring
            ? request.NextDueDate ?? CreateTransactionCommandHandler.Advance(
                transaction.TransactionDate,
                transaction.RecurrenceUnit!,
                transaction.RecurrenceInterval!.Value)
            : null;

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }

    private static void Revert(Domain.Entities.Wallet wallet, decimal amount, TransactionType type)
    {
        wallet.Balance += type == TransactionType.Income ? -amount : amount;
    }

    private static void Apply(Domain.Entities.Wallet wallet, decimal amount, TransactionType type)
    {
        wallet.Balance += type == TransactionType.Income ? amount : -amount;
    }
}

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
                          ?? throw new DomainException("Giao dịch không tồn tại.");

        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        if (lockedThrough is not null && transaction.TransactionDate <= lockedThrough)
        {
            throw new DomainException("Giao dịch thuộc tháng đã chốt sổ, không thể xóa.");
        }

        var wallet = await _context.Wallets.FindAsync([transaction.WalletId], cancellationToken)
                     ?? throw new DomainException("Ví không tồn tại.");

        wallet.Balance += transaction.Type == TransactionType.Income
            ? -transaction.Amount
            : transaction.Amount;

        _context.Transactions.Remove(transaction);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
