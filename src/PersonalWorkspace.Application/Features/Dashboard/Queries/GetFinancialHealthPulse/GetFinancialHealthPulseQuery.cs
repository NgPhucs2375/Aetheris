using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Dashboard.Queries.GetFinancialHealthPulse;

public sealed record GetFinancialHealthPulseQuery(int? Year = null, int? Month = null)
    : IRequest<FinancialHealthPulseDto>;

public sealed class GetFinancialHealthPulseQueryHandler
    : IRequestHandler<GetFinancialHealthPulseQuery, FinancialHealthPulseDto>
{
    private readonly IApplicationDbContext _context;

    public GetFinancialHealthPulseQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<FinancialHealthPulseDto> Handle(
        GetFinancialHealthPulseQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var targetYear = request.Year ?? now.Year;
        var targetMonth = request.Month ?? now.Month;

        var monthStart = new DateTime(targetYear, targetMonth, 1);
        var monthEnd = monthStart.AddMonths(1);
        var daysInMonth = DateTime.DaysInMonth(targetYear, targetMonth);

        var transactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && !t.IsAdjustment
                        && t.TransactionDate >= monthStart
                        && t.TransactionDate < monthEnd)
            .Select(t => new
            {
                t.WalletId,
                t.CategoryId,
                t.Type,
                t.Amount
            })
            .ToListAsync(cancellationToken);

        var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
        var walletCurrencies = await _context.Wallets
            .AsNoTracking()
            .ToDictionaryAsync(w => w.Id, w => w.Currency, cancellationToken);

        decimal ToVnd(Guid walletId, decimal amount)
        {
            var currency = walletCurrencies.GetValueOrDefault(walletId, "VND").ToUpperInvariant();
            return amount * rates.GetValueOrDefault(currency, 1m);
        }

        decimal totalIncomeVnd = 0m;
        decimal totalExpenseVnd = 0m;
        var spendByCategory = new Dictionary<Guid, decimal>();

        foreach (var tx in transactions)
        {
            var amountVnd = ToVnd(tx.WalletId, tx.Amount);
            if (tx.Type == TransactionType.Income)
            {
                totalIncomeVnd += amountVnd;
            }
            else if (tx.Type == TransactionType.Expense)
            {
                totalExpenseVnd += amountVnd;
                spendByCategory[tx.CategoryId] = spendByCategory.GetValueOrDefault(tx.CategoryId) + amountVnd;
            }
        }

        var savingsRate = totalIncomeVnd > 0m
            ? Math.Round((totalIncomeVnd - totalExpenseVnd) * 100m / totalIncomeVnd, 1)
            : 0m;

        var elapsedDays = (targetYear == now.Year && targetMonth == now.Month)
            ? Math.Max(1, now.Day)
            : daysInMonth;

        var dailyAverageExpense = Math.Round(totalExpenseVnd / elapsedDays, 0);
        var projectedMonthExpense = dailyAverageExpense * daysInMonth;

        var categories = await _context.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => new { c.Name, c.ColorHex }, cancellationToken);

        var topCategories = spendByCategory
            .OrderByDescending(kv => kv.Value)
            .Take(3)
            .Select(kv =>
            {
                var cat = categories.GetValueOrDefault(kv.Key);
                var share = totalExpenseVnd > 0m
                    ? Math.Round(kv.Value * 100m / totalExpenseVnd, 1)
                    : 0m;

                return new TopCategorySpendDto(
                    kv.Key,
                    cat?.Name ?? "Danh mục khác",
                    cat?.ColorHex,
                    kv.Value,
                    share);
            })
            .ToList();

        return new FinancialHealthPulseDto(
            targetYear,
            targetMonth,
            savingsRate,
            dailyAverageExpense,
            projectedMonthExpense,
            topCategories);
    }
}