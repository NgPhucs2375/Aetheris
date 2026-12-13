using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Dashboard.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery(int? Year = null, int? Month = null)
    : IRequest<DashboardSummaryDto>;

public sealed class GetDashboardSummaryQueryHandler
    : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private readonly IApplicationDbContext _context;

    public GetDashboardSummaryQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardSummaryDto> Handle(
        GetDashboardSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var targetYear = request.Year ?? now.Year;
        var targetMonth = request.Month ?? now.Month;
        var monthStart = new DateTime(targetYear, targetMonth, 1);
        var monthEnd = monthStart.AddMonths(1);

        var monthTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(transaction => !transaction.IsDeleted
                                  && transaction.TransactionDate >= monthStart
                                  && transaction.TransactionDate < monthEnd)
            .Select(transaction => new
            {
                transaction.Amount,
                transaction.Type,
                transaction.CategoryId,
                transaction.WalletId
            })
            .ToListAsync(cancellationToken);

        var allWallets = await _context.Wallets
            .AsNoTracking()
            .Select(wallet => new { wallet.Id, wallet.Balance, wallet.Currency, wallet.IsArchived })
            .ToListAsync(cancellationToken);

        var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
        decimal RateFor(string currency) => rates.GetValueOrDefault(currency.ToUpperInvariant(), 1m);
        var walletRates = allWallets.ToDictionary(w => w.Id, w => RateFor(w.Currency));

        var income = monthTransactions
            .Where(transaction => transaction.Type == TransactionType.Income)
            .Sum(transaction => transaction.Amount * walletRates.GetValueOrDefault(transaction.WalletId, 1m));

        var expense = monthTransactions
            .Where(transaction => transaction.Type == TransactionType.Expense)
            .Sum(transaction => transaction.Amount * walletRates.GetValueOrDefault(transaction.WalletId, 1m));

        var activeWallets = allWallets.Where(wallet => !wallet.IsArchived).ToList();
        var walletTotalVnd = activeWallets.Sum(wallet => wallet.Balance * RateFor(wallet.Currency));

        var vaultCount = await _context.VaultDocuments
            .AsNoTracking()
            .CountAsync(document => document.Status != DocumentStatus.Purged, cancellationToken);

        var tasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(task => !task.IsDeleted)
            .Select(task => task.Status)
            .ToListAsync(cancellationToken);

        var activeTaskCount = tasks.Count(status =>
            status is TaskStatus.Scheduled or TaskStatus.InProgress);
        var overdueTaskCount = tasks.Count(status => status == TaskStatus.Overdue);

        var goals = await _context.Goals
            .AsNoTracking()
            .Select(goal => new { goal.TargetAmount, goal.CurrentAmount })
            .ToListAsync(cancellationToken);

        var activeGoalCount = goals.Count(g => g.CurrentAmount < g.TargetAmount);
        var totalGoalTarget = goals.Sum(g => g.TargetAmount);
        var totalGoalSaved = goals.Sum(g => g.CurrentAmount);
        var overallGoalProgress = totalGoalTarget > 0m
            ? Math.Min(100m, Math.Round(totalGoalSaved * 100m / totalGoalTarget, 1))
            : 0m;

        var limitedCategories = await _context.Categories
            .AsNoTracking()
            .Where(category => category.Type == TransactionType.Expense
                               && category.MonthlyLimit != null
                               && category.MonthlyLimit > 0m)
            .ToListAsync(cancellationToken);

        var expenseByCategory = monthTransactions
            .Where(transaction => transaction.Type == TransactionType.Expense)
            .GroupBy(transaction => transaction.CategoryId)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(transaction => transaction.Amount * walletRates.GetValueOrDefault(transaction.WalletId, 1m)));

        var alerts = limitedCategories
            .Select(category =>
            {
                var limit = category.MonthlyLimit!.Value;
                var spent = expenseByCategory.GetValueOrDefault(category.Id);
                var evaluation = BudgetStateMachine.Evaluate(BudgetState.Healthy, spent, limit);

                return new BudgetAlertDto(
                    category.Id,
                    category.Name,
                    limit,
                    spent,
                    Math.Round(evaluation.Ratio * 100m, 1),
                    evaluation.CurrentState);
            })
            .OrderByDescending(alert => alert.Status)
            .ThenByDescending(alert => alert.RatioPercent)
            .ToList();

        return new DashboardSummaryDto(
            income,
            expense,
            income - expense,
            activeWallets.Sum(wallet => wallet.Balance),
            walletTotalVnd,
            vaultCount,
            activeTaskCount,
            overdueTaskCount,
            activeGoalCount,
            overallGoalProgress,
            alerts);
    }
}