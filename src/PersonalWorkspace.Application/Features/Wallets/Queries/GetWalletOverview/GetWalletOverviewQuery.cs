// GetWalletOverviewQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Wallets.Queries.GetWalletOverview;

public sealed record GetWalletOverviewQuery(int Year, int Month) : IRequest<WalletOverviewDto>;

public sealed class GetWalletOverviewQueryHandler : IRequestHandler<GetWalletOverviewQuery, WalletOverviewDto>
{
    private readonly IApplicationDbContext _context;

    public GetWalletOverviewQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<WalletOverviewDto> Handle(
        GetWalletOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var monthStartUtc = new DateTime(request.Year, request.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStartUtc = monthStartUtc.AddMonths(1);

        var wallets = await _context.Wallets
            .AsNoTracking()
            .OrderBy(w => w.IsArchived)
            .ThenBy(w => w.Name)
            .Select(w => new
            {
                w.Id,
                w.Name,
                w.Balance,
                w.Currency,
                w.IsArchived
            })
            .ToListAsync(cancellationToken);

        var monthlyTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.TransactionDate >= monthStartUtc
                        && t.TransactionDate < nextMonthStartUtc)
            .Select(t => new { t.WalletId, t.Type, t.Amount })
            .ToListAsync(cancellationToken);

        var transactionsByWallet = monthlyTransactions
            .GroupBy(t => t.WalletId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var balancesByCurrency = wallets
            .Where(w => !w.IsArchived)
            .GroupBy(w => w.Currency.ToUpperInvariant())
            .OrderBy(g => g.Key)
            .Select(g => new CurrencyBalanceDto(
                g.Key,
                g.Sum(w => w.Balance),
                g.Count()))
            .ToList();

        var walletStats = new List<WalletMonthlyStatDto>(wallets.Count);

        foreach (var wallet in wallets)
        {
            var walletTx = transactionsByWallet.GetValueOrDefault(wallet.Id);

            var income = walletTx?
                .Where(t => t.Type == TransactionType.Income)
                .Sum(t => t.Amount) ?? 0m;

            var expense = walletTx?
                .Where(t => t.Type == TransactionType.Expense)
                .Sum(t => t.Amount) ?? 0m;

            walletStats.Add(new WalletMonthlyStatDto(
                wallet.Id,
                wallet.Name,
                wallet.Currency,
                wallet.Balance,
                wallet.IsArchived,
                income,
                expense,
                income - expense));
        }

        return new WalletOverviewDto(
            request.Year,
            request.Month,
            balancesByCurrency,
            walletStats);
    }
}