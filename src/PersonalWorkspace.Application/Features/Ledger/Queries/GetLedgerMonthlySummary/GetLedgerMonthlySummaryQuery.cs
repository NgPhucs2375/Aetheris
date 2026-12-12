// GetLedgerMonthlySummaryQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Ledger.Queries.GetLedgerMonthlySummary;

public sealed record GetLedgerMonthlySummaryQuery(int Year, int Month) : IRequest<LedgerMonthlySummaryDto>;

public sealed class GetLedgerMonthlySummaryQueryHandler
    : IRequestHandler<GetLedgerMonthlySummaryQuery, LedgerMonthlySummaryDto>
{
    private readonly IApplicationDbContext _context;

    public GetLedgerMonthlySummaryQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<LedgerMonthlySummaryDto> Handle(
        GetLedgerMonthlySummaryQuery request,
        CancellationToken cancellationToken)
    {
        var from = new DateTime(request.Year, request.Month, 1);
        var to = from.AddMonths(1);

        var lockedThrough = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        var isLocked = lockedThrough is not null && from <= lockedThrough;

        var transactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.TransactionDate >= from
                        && t.TransactionDate < to)
            .Select(t => new
            {
                t.WalletId,
                t.Type,
                t.Amount,
                t.IsAdjustment
            })
            .ToListAsync(cancellationToken);

        var rates = await WorkspaceSettings.GetExchangeRatesAsync(_context, cancellationToken);
        var walletCurrencies = await _context.Wallets
            .AsNoTracking()
            .ToDictionaryAsync(w => w.Id, w => w.Currency, cancellationToken);

        decimal totalIncomeVnd = 0m;
        decimal totalExpenseVnd = 0m;

        foreach (var tx in transactions)
        {
            var currency = walletCurrencies.GetValueOrDefault(tx.WalletId, "VND").ToUpperInvariant();
            var amountVnd = tx.Amount * rates.GetValueOrDefault(currency, 1m);

            if (tx.Type == TransactionType.Income)
            {
                totalIncomeVnd += amountVnd;
            }
            else
            {
                totalExpenseVnd += amountVnd;
            }
        }

        return new LedgerMonthlySummaryDto(
            request.Year,
            request.Month,
            isLocked,
            transactions.Count,
            transactions.Count(t => t.IsAdjustment),
            totalIncomeVnd,
            totalExpenseVnd,
            totalIncomeVnd - totalExpenseVnd);
    }
}