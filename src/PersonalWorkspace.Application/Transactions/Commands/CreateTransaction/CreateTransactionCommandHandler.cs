using MediatR;
using Microsoft.EntityFrameworkCore;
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

        var transactionDate = request.TransactionDate ?? DateTime.Now;
        wallet.Balance += request.Type == TransactionType.Income ? request.Amount : -request.Amount;

        var transaction = new Transaction
        {
            WalletId = wallet.Id,
            CategoryId = category.Id,
            Amount = request.Amount,
            Type = request.Type,
            TransactionDate = transactionDate,
            Note = request.Note
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync(cancellationToken);

        BudgetState? budgetStatus = null;
        if (request.Type == TransactionType.Expense && category.MonthlyLimit is > 0m)
        {
            var monthStart = new DateTime(transactionDate.Year, transactionDate.Month, 1);
            var monthEnd = monthStart.AddMonths(1);

            var spentAmounts = await _context.Transactions
                .AsNoTracking()
                .Where(candidate => candidate.CategoryId == category.Id
                                    && candidate.Type == TransactionType.Expense
                                    && candidate.TransactionDate >= monthStart
                                    && candidate.TransactionDate < monthEnd)
                .Select(candidate => candidate.Amount)
                .ToListAsync(cancellationToken);

            budgetStatus = BudgetStateMachine.Evaluate(
                BudgetState.Healthy,
                spentAmounts.Sum(),
                category.MonthlyLimit.Value);
        }

        return new CreateTransactionResult(transaction.Id, wallet.Balance, budgetStatus);
    }
}
