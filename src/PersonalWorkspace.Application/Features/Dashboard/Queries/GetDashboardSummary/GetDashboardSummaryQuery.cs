using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Dashboard.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery : IRequest<DashboardSummaryDto>;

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
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var monthTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(transaction => transaction.TransactionDate >= monthStart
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

        var balances = allWallets.Where(wallet => !wallet.IsArchived).ToList();
        var walletTotalVnd = balances.Sum(wallet => wallet.Balance * RateFor(wallet.Currency));

        var vaultCount = await _context.VaultDocuments
            .AsNoTracking()
            .CountAsync(document => document.Status != DocumentStatus.Purged, cancellationToken);

        var activeTaskCount = await _context.ScheduleTasks
            .AsNoTracking()
            .CountAsync(
                task => task.Status == TaskStatus.Scheduled || task.Status == TaskStatus.InProgress,
                cancellationToken);

        var limitedCategories = await _context.Categories
            .AsNoTracking()
            .Where(category => category.Type == TransactionType.Expense
                               && category.MonthlyLimit != null
                               && category.MonthlyLimit > 0)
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
                var spent = expenseByCategory.GetValueOrDefault(category.Id);
                return new BudgetAlertDto(
                    category.Id,
                    category.Name,
                    category.MonthlyLimit!.Value,
                    spent,
                    BudgetStateMachine.Evaluate(BudgetState.Healthy, spent, category.MonthlyLimit!.Value));
            })
            .OrderByDescending(alert => alert.Status)
            .ToList();

        return new DashboardSummaryDto(
            income,
            expense,
            balances.Sum(wallet => wallet.Balance),
            walletTotalVnd,
            vaultCount,
            activeTaskCount,
            alerts);
    }
}
