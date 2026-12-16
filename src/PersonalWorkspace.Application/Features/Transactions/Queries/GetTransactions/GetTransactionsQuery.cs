// GetTransactionsQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Transactions.Queries.GetTransactions;

public sealed record GetTransactionsQuery(
    int Year,
    int Month,
    Guid? WalletId = null,
    Guid? CategoryId = null,
    TransactionType? Type = null,
    string? Search = null) : IRequest<IReadOnlyList<TransactionDto>>;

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

        var query = _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.TransactionDate >= from
                        && t.TransactionDate < to);

        if (request.WalletId.HasValue)
        {
            query = query.Where(t => t.WalletId == request.WalletId.Value);
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == request.CategoryId.Value);
        }

        if (request.Type.HasValue)
        {
            query = query.Where(t => t.Type == request.Type.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var escaped = request.Search.Trim()
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);
            var pattern = $"%{escaped}%";

            query = query.Where(t =>
                (t.Note != null && EF.Functions.Like(t.Note, pattern, "\\")) ||
                EF.Functions.Like(t.Category!.Name, pattern, "\\") ||
                EF.Functions.Like(t.Wallet!.Name, pattern, "\\"));
        }

        return await query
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
                transaction.Unit.HasValue
                    ? transaction.Unit.Value.ToString().ToLowerInvariant()
                    : null,
                transaction.RecurrenceInterval,
                transaction.NextDueDate,
                transaction.IsAdjustment))
            .ToListAsync(cancellationToken);
    }
}