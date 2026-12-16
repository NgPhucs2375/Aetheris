using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.Categories.Queries.GetCategorySpendingSummary;

public sealed record GetCategorySpendingSummaryQuery(int Year, int Month)
    : IRequest<IReadOnlyList<CategorySpendingDto>>;

public sealed class GetCategorySpendingSummaryQueryHandler
    : IRequestHandler<GetCategorySpendingSummaryQuery, IReadOnlyList<CategorySpendingDto>>
{
    private readonly IApplicationDbContext _context;

    public GetCategorySpendingSummaryQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CategorySpendingDto>> Handle(
        GetCategorySpendingSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var monthStartUtc = new DateTime(request.Year, request.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStartUtc = monthStartUtc.AddMonths(1);

        var expenseCategories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.Type == TransactionType.Expense)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var monthlyExpenses = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.Type == TransactionType.Expense
                        && t.TransactionDate >= monthStartUtc
                        && t.TransactionDate < nextMonthStartUtc)
            .Select(t => new { t.CategoryId, t.WalletId, t.Amount })
            .ToListAsync(cancellationToken);

        var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
        var walletCurrencies = await _context.Wallets
            .AsNoTracking()
            .ToDictionaryAsync(w => w.Id, w => w.Currency, cancellationToken);

        var spentByCategory = monthlyExpenses
            .GroupBy(t => t.CategoryId)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(transaction =>
                {
                    var currency = walletCurrencies.GetValueOrDefault(transaction.WalletId, "VND")
                        .ToUpperInvariant();
                    return transaction.Amount * rates.GetValueOrDefault(currency, 1m);
                }));

        var results = new List<CategorySpendingDto>(expenseCategories.Count);

        foreach (var category in expenseCategories)
        {
            var actualSpent = spentByCategory.GetValueOrDefault(category.Id, 0m);
            var limit = category.MonthlyLimit;

            decimal? remaining = limit.HasValue ? limit.Value - actualSpent : null;
            decimal? usagePercent = limit is > 0m
                ? Math.Round(actualSpent / limit.Value * 100m, 2)
                : null;

            var (status, isEscalated) = limit is > 0m
                            ? ResolveBudgetState(actualSpent, limit.Value)
                            : (BudgetState.Healthy, false);

            results.Add(new CategorySpendingDto(
                category.Id,
                category.Name,
                category.ColorHex,
                limit,
                actualSpent,
                remaining,
                usagePercent,
                status,
                isEscalated));
        }

        return results;
    }

    private static (BudgetState Status, bool IsEscalated) ResolveBudgetState(decimal actualSpent, decimal limit)
    {
        var evaluation = BudgetStateMachine.Evaluate(BudgetState.Healthy, actualSpent, limit);
        return (evaluation.CurrentState, evaluation.IsEscalated);
    }
}