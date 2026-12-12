using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;

public sealed class CreateTransactionCommandHandler
    : IRequestHandler<CreateTransactionCommand, CreateTransactionResult>
{
    private readonly IApplicationDbContext _context;

    public CreateTransactionCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CreateTransactionResult> Handle(
        CreateTransactionCommand request,
        CancellationToken cancellationToken)
    {
        var wallet = await _context.Wallets.FindAsync([request.WalletId], cancellationToken)
                     ?? throw new DomainException("Ví không tồn tại.");

        var category = await _context.Categories.FindAsync([request.CategoryId], cancellationToken)
                       ?? throw new DomainException("Danh mục không tồn tại.");

        if (wallet.IsArchived)
        {
            throw new DomainException("Ví đã được lưu trữ, không thể ghi giao dịch.");
        }

        if (category.Type != request.Type)
        {
            throw new DomainException("Loại giao dịch không khớp với danh mục.");
        }

        if (request.Type == TransactionType.Expense && request.Amount > wallet.Balance)
        {
            throw new DomainException(
                $"Số dư ví không đủ để chi {request.Amount:N0}. Số dư hiện tại: {wallet.Balance:N0}.");
        }

        if (request.AttachmentDocId is not null
            && await _context.VaultDocuments.FindAsync([request.AttachmentDocId.Value], cancellationToken) is null)
        {
            throw new DomainException("Tài liệu đính kèm không tồn tại.");
        }

        var transactionDate = request.TransactionDate ?? DateTime.Now;

        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        if (lockedThrough is not null && transactionDate <= lockedThrough && !request.IsAdjustment)
        {
            throw new DomainException(
                "Tháng này đã chốt sổ. Đánh dấu \"Bút toán điều chỉnh\" để ghi giao dịch.");
        }

        var nextDueDate = request.NextDueDate;
        if (request.IsRecurring && nextDueDate is null)
        {
            nextDueDate = Advance(transactionDate, request.RecurrenceUnit!, request.RecurrenceInterval ?? 1);
        }

        wallet.Balance += request.Type == TransactionType.Income ? request.Amount : -request.Amount;

        var transaction = new Transaction
        {
            WalletId = wallet.Id,
            CategoryId = category.Id,
            Amount = request.Amount,
            Type = request.Type,
            TransactionDate = transactionDate,
            Note = request.Note,
            AttachmentDocId = request.AttachmentDocId,
            IsRecurring = request.IsRecurring,
            RecurrenceUnit = request.IsRecurring ? request.RecurrenceUnit : null,
            RecurrenceInterval = request.IsRecurring ? request.RecurrenceInterval ?? 1 : null,
            NextDueDate = nextDueDate,
            IsAdjustment = request.IsAdjustment
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync(cancellationToken);

        BudgetState? budgetStatus = null;
        if (request.Type == TransactionType.Expense && category.MonthlyLimit is > 0m)
        {
            var monthStart = new DateTime(transactionDate.Year, transactionDate.Month, 1);
            var monthEnd = monthStart.AddMonths(1);

            var spentEntries = await _context.Transactions
                .AsNoTracking()
                .Where(candidate => candidate.CategoryId == category.Id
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

            budgetStatus = BudgetStateMachine.Evaluate(
                BudgetState.Healthy,
                totalSpentVnd,
                category.MonthlyLimit.Value);
        }

        return new CreateTransactionResult(transaction.Id, wallet.Balance, budgetStatus);
    }

    internal static DateTime Advance(DateTime from, string unit, int interval)
    {
        return unit switch
        {
            "daily" => from.AddDays(interval),
            "weekly" => from.AddDays(7 * interval),
            "monthly" => from.AddMonths(interval),
            "yearly" => from.AddYears(interval),
            _ => throw new DomainException("Chu kỳ lặp không hợp lệ.")
        };
    }
}
