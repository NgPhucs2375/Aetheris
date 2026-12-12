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

namespace PersonalWorkspace.Application.Transactions.Commands.ExecuteRecurringTransaction;

public sealed record ExecuteRecurringTransactionCommand(
    Guid TransactionId,
    DateTime? ActualDate = null) : IRequest<CreateTransactionResultDto>;

public sealed class ExecuteRecurringTransactionCommandHandler
    : IRequestHandler<ExecuteRecurringTransactionCommand, CreateTransactionResultDto>
{
    private readonly IApplicationDbContext _context;

    public ExecuteRecurringTransactionCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CreateTransactionResultDto> Handle(
        ExecuteRecurringTransactionCommand request,
        CancellationToken cancellationToken)
    {
        var templateTx = await _context.Transactions.FindAsync([request.TransactionId], cancellationToken)
                         ?? throw new BusinessRuleException(
                             DomainErrorCode.EntityNotFound,
                             "Giao dịch định kỳ không tồn tại.");

        if (templateTx.IsDeleted || !templateTx.IsRecurring || !templateTx.Unit.HasValue || !templateTx.NextDueDate.HasValue)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InvalidStateTransition,
                "Giao dịch này không phải giao dịch định kỳ đang hoạt động.");
        }

        var wallet = await _context.Wallets.FindAsync([templateTx.WalletId], cancellationToken)
                     ?? throw new BusinessRuleException(
                         DomainErrorCode.EntityNotFound,
                         "Ví không tồn tại.");

        if (wallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Ví đã được lưu trữ, không thể ghi nhận giao dịch định kỳ.");
        }

        var category = await _context.Categories.FindAsync([templateTx.CategoryId], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Danh mục không tồn tại.");

        if (templateTx.Type == TransactionType.Expense && templateTx.Amount > wallet.Balance)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InsufficientBalance,
                $"Số dư ví '{wallet.Name}' không đủ để thanh toán khoản định kỳ {templateTx.Amount:N0}.");
        }

        var occurredAt = request.ActualDate ?? templateTx.NextDueDate.Value;
        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        if (lockedThrough is not null && occurredAt <= lockedThrough)
        {
            throw new BusinessRuleException(
                DomainErrorCode.LedgerMonthLocked,
                "Kỳ sổ cái của ngày ghi nhận đã chốt sổ.");
        }

        wallet.Balance += templateTx.Type == TransactionType.Income ? templateTx.Amount : -templateTx.Amount;

        var generatedTx = new Transaction
        {
            WalletId = wallet.Id,
            CategoryId = category.Id,
            Amount = templateTx.Amount,
            Type = templateTx.Type,
            TransactionDate = occurredAt,
            Note = templateTx.Note,
            AttachmentDocId = templateTx.AttachmentDocId,
            IsRecurring = false
        };

        templateTx.NextDueDate = RecurrenceCalculatorHelper.Advance(
            templateTx.NextDueDate.Value,
            templateTx.Unit.Value,
            templateTx.RecurrenceInterval ?? 1);

        _context.Transactions.Add(generatedTx);
        await _context.SaveChangesAsync(cancellationToken);

        BudgetState? budgetStatus = null;
        if (generatedTx.Type == TransactionType.Expense && category.MonthlyLimit is > 0m)
        {
            var monthStart = new DateTime(occurredAt.Year, occurredAt.Month, 1, 0, 0, 0, occurredAt.Kind);
            var monthEnd = monthStart.AddMonths(1);

            var spentEntries = await _context.Transactions
                .AsNoTracking()
                .Where(t => !t.IsDeleted
                            && t.CategoryId == category.Id
                            && t.Type == TransactionType.Expense
                            && t.TransactionDate >= monthStart
                            && t.TransactionDate < monthEnd)
                .Select(t => new { t.Amount, t.WalletId })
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
                category.MonthlyLimit.Value).CurrentState;
        }

        return new CreateTransactionResultDto(generatedTx.Id, wallet.Balance, budgetStatus);
    }
}