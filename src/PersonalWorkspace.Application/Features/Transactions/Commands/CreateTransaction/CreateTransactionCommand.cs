// CreateTransactionCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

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
    RecurrenceUnit? Unit = null,
    int? RecurrenceInterval = null,
    DateTime? NextDueDate = null,
    bool IsAdjustment = false) : IRequest<CreateTransactionResultDto>;

public sealed class CreateTransactionCommandHandler
    : IRequestHandler<CreateTransactionCommand, CreateTransactionResultDto>
{
    private readonly IApplicationDbContext _context;

    public CreateTransactionCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CreateTransactionResultDto> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken)
    {
        var wallet = await _context.Wallets.FindAsync([request.WalletId], cancellationToken)
                     ?? throw new BusinessRuleException(
                         DomainErrorCode.EntityNotFound,
                         "Ví không tồn tại.");

        if (wallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Ví đã được lưu trữ, không thể ghi giao dịch mới.");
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

        if (request.Type == TransactionType.Expense && request.Amount > wallet.Balance)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InsufficientBalance,
                $"Số dư ví không đủ để chi {request.Amount:N0}. Số dư hiện tại: {wallet.Balance:N0}.");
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

        var transactionDate = request.TransactionDate ?? DateTime.UtcNow;

        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        if (lockedThrough is not null && transactionDate <= lockedThrough && !request.IsAdjustment)
        {
            throw new BusinessRuleException(
                DomainErrorCode.LedgerMonthLocked,
                "Kỳ sổ cái tháng này đã chốt sổ. Hãy bật \"Bút toán điều chỉnh\" để ghi nhận.");
        }

        var interval = request.IsRecurring ? request.RecurrenceInterval ?? 1 : (int?)null;
        var nextDueDate = request.NextDueDate;
        if (request.IsRecurring && nextDueDate is null)
        {
            nextDueDate = RecurrenceCalculatorHelper.Advance(transactionDate, request.Unit!.Value, interval!.Value);
        }

        wallet.Balance += request.Type == TransactionType.Income ? request.Amount : -request.Amount;

        var transaction = new Transaction
        {
            WalletId = wallet.Id,
            CategoryId = category.Id,
            Amount = request.Amount,
            Type = request.Type,
            TransactionDate = transactionDate,
            Note = request.Note?.Trim(),
            AttachmentDocId = request.AttachmentDocId,
            IsRecurring = request.IsRecurring,
            Unit = request.IsRecurring ? request.Unit : null,
            RecurrenceInterval = interval,
            NextDueDate = request.IsRecurring ? nextDueDate : null,
            IsAdjustment = request.IsAdjustment
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync(cancellationToken);

        BudgetState? budgetStatus = null;
        if (request.Type == TransactionType.Expense && category.MonthlyLimit is > 0m)
        {
            var monthStart = new DateTime(transactionDate.Year, transactionDate.Month, 1, 0, 0, 0, transactionDate.Kind);
            var monthEnd = monthStart.AddMonths(1);

            var spentEntries = await _context.Transactions
                .AsNoTracking()
                .Where(candidate => !candidate.IsDeleted
                                    && candidate.CategoryId == category.Id
                                    && candidate.Type == TransactionType.Expense
                                    && candidate.TransactionDate >= monthStart
                                    && candidate.TransactionDate < monthEnd)
                .Select(candidate => new { candidate.Amount, candidate.WalletId })
                .ToListAsync(cancellationToken);

            var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
            var walletCurrencies = await _context.Wallets
                .AsNoTracking()
                .ToDictionaryAsync(w => w.Id, w => w.Currency, cancellationToken);

            var totalSpentVnd = spentEntries.Sum(entry =>
            {
                var currency = walletCurrencies.GetValueOrDefault(entry.WalletId, "VND").ToUpperInvariant();
                return entry.Amount * rates.GetValueOrDefault(currency, 1m);
            });

            var evaluation = BudgetStateMachine.Evaluate(
                BudgetState.Healthy,
                totalSpentVnd,
                category.MonthlyLimit.Value);

            budgetStatus = evaluation.CurrentState;
        }

        return new CreateTransactionResultDto(transaction.Id, wallet.Balance, budgetStatus);
    }
}