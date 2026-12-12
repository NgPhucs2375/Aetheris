using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.Transactions.Queries.GetTransactions;

public sealed record GetTransactionsQuery(int Year, int Month) : IRequest<IReadOnlyList<TransactionDto>>;

public sealed class GetTransactionsQueryHandler
    : IRequestHandler<GetTransactionsQuery, IReadOnlyList<TransactionDto>>
{
    private readonly IApplicationDbContext _context;

    public GetTransactionsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TransactionDto>> Handle(
        GetTransactionsQuery request,
        CancellationToken cancellationToken)
    {
        var from = new DateTime(request.Year, request.Month, 1);
        var to = from.AddMonths(1);

        return await _context.Transactions
            .AsNoTracking()
            .Include(transaction => transaction.Wallet)
            .Include(transaction => transaction.Category)
            .Include(transaction => transaction.AttachmentDoc)
            .Where(transaction => transaction.TransactionDate >= from
                                  && transaction.TransactionDate < to)
            .OrderByDescending(transaction => transaction.TransactionDate)
            .Select(transaction => new TransactionDto(
                transaction.Id,
                transaction.WalletId,
                transaction.CategoryId,
                transaction.Amount,
                transaction.Type,
                transaction.TransactionDate,
                transaction.Note,
                transaction.Wallet!.Name,
                transaction.Category!.Name,
                transaction.Category!.ColorHex,
                transaction.AttachmentDocId,
                transaction.AttachmentDoc != null ? transaction.AttachmentDoc.Title : null,
                transaction.IsRecurring,
                transaction.RecurrenceUnit,
                transaction.RecurrenceInterval,
                transaction.NextDueDate,
                transaction.IsAdjustment))
            .ToListAsync(cancellationToken);
    }
}
