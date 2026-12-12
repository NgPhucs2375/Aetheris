// UpdateTransactionCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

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
    RecurrenceUnit? Unit = null,
    int? RecurrenceInterval = null,
    DateTime? NextDueDate = null,
    bool IsAdjustment = false) : IRequest<Unit>;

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
                          ?? throw new BusinessRuleException(
                              DomainErrorCode.EntityNotFound,
                              "Giao dịch không tồn tại.");

        if (transaction.IsDeleted)
        {
            throw new BusinessRuleException(
                DomainErrorCode.EntityNotFound,
                "Giao dịch đã bị xóa, không thể chỉnh sửa.");
        }

        var oldWallet = await _context.Wallets.FindAsync([transaction.WalletId], cancellationToken)
                        ?? throw new BusinessRuleException(
                            DomainErrorCode.EntityNotFound,
                            "Ví cũ không tồn tại.");

        if (oldWallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Ví gốc của giao dịch đang ở trạng thái lưu trữ, không thể chỉnh sửa.");
        }

        var newWallet = transaction.WalletId == request.WalletId
            ? oldWallet
            : await _context.Wallets.FindAsync([request.WalletId], cancellationToken)
              ?? throw new BusinessRuleException(
                  DomainErrorCode.EntityNotFound,
                  "Ví mới không tồn tại.");

        if (newWallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Ví đích đã được lưu trữ, không thể chuyển giao dịch vào ví này.");
        }

        var category = await _context.Categories.FindAsync([request.CategoryId], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Danh mục không tồn tại.");

        if (category.Type != request.Type)
        {
            throw new BusinessRuleException(
                DomainErrorCode.TransactionTypeMismatch,
                "Loại giao dịch không khớp với loại của danh mục.");
        }

        if (request.AttachmentDocId.HasValue)
        {
            var document = await _context.VaultDocuments.FindAsync([request.AttachmentDocId.Value], cancellationToken)
                           ?? throw new BusinessRuleException(
                               DomainErrorCode.EntityNotFound,
                               "Tài liệu đính kèm không tồn tại.");

            if (document.Status == DocumentStatus.Purged)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.DocumentPurged,
                    "Không thể đính kèm tài liệu đã bị tiêu hủy.");
            }
        }

        var transactionDate = request.TransactionDate ?? transaction.TransactionDate;
        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        if (lockedThrough is not null
            && (transaction.TransactionDate <= lockedThrough || transactionDate <= lockedThrough)
            && !request.IsAdjustment)
        {
            throw new BusinessRuleException(
                DomainErrorCode.LedgerMonthLocked,
                "Kỳ sổ cái tháng này đã chốt sổ. Hãy bật \"Bút toán điều chỉnh\" để chỉnh sửa.");
        }

        Revert(oldWallet, transaction.Amount, transaction.Type);
        var projectedBalance = newWallet.Balance
                               + (request.Type == TransactionType.Income ? request.Amount : -request.Amount);

        if (projectedBalance < 0m)
        {
            Apply(oldWallet, transaction.Amount, transaction.Type);
            throw new BusinessRuleException(
                DomainErrorCode.InsufficientBalance,
                $"Số dư ví không đủ để chi {request.Amount:N0}. Số dư khả dụng: {newWallet.Balance:N0}.");
        }

        Apply(newWallet, request.Amount, request.Type);

        var interval = request.IsRecurring ? request.RecurrenceInterval ?? 1 : (int?)null;

        transaction.WalletId = request.WalletId;
        transaction.CategoryId = request.CategoryId;
        transaction.Amount = request.Amount;
        transaction.Type = request.Type;
        transaction.TransactionDate = transactionDate;
        transaction.Note = request.Note?.Trim();
        transaction.AttachmentDocId = request.AttachmentDocId;
        transaction.IsAdjustment = transaction.IsAdjustment || request.IsAdjustment;
        transaction.IsRecurring = request.IsRecurring;
        transaction.Unit = request.IsRecurring ? request.Unit : null;
        transaction.RecurrenceInterval = interval;
        transaction.NextDueDate = request.IsRecurring
            ? request.NextDueDate ?? RecurrenceCalculatorHelper.Advance(
                transaction.TransactionDate,
                transaction.Unit!.Value,
                interval!.Value)
            : null;

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }

    private static void Revert(Wallet wallet, decimal amount, TransactionType type)
    {
        wallet.Balance += type == TransactionType.Income ? -amount : amount;
    }

    private static void Apply(Wallet wallet, decimal amount, TransactionType type)
    {
        wallet.Balance += type == TransactionType.Income ? amount : -amount;
    }
}