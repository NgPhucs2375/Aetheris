using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Templates.Queries.GetPendingLedgerTemplatesForMonth;

public sealed record GetPendingLedgerTemplatesForMonthQuery(int Year, int Month)
    : IRequest<IReadOnlyList<PendingTemplateDto>>;

public sealed class GetPendingLedgerTemplatesForMonthQueryHandler
    : IRequestHandler<GetPendingLedgerTemplatesForMonthQuery, IReadOnlyList<PendingTemplateDto>>
{
    private readonly IApplicationDbContext _context;

    public GetPendingLedgerTemplatesForMonthQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<PendingTemplateDto>> Handle(
        GetPendingLedgerTemplatesForMonthQuery request,
        CancellationToken cancellationToken)
    {
        var monthStart = new DateTime(request.Year, request.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);

        var templates = await _context.LedgerTemplates
            .AsNoTracking()
            .OrderBy(t => t.DayOfMonth)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        if (templates.Count == 0)
        {
            return [];
        }

        var existingTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted
                        && t.TransactionDate >= monthStart
                        && t.TransactionDate < nextMonthStart)
            .Select(t => new
            {
                t.WalletId,
                t.CategoryId,
                t.Type,
                t.Amount,
                t.Note
            })
            .ToListAsync(cancellationToken);

        var wallets = await _context.Wallets
            .AsNoTracking()
            .ToDictionaryAsync(w => w.Id, w => new { w.Name, w.IsArchived }, cancellationToken);

        var categories = await _context.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => new { c.Name, c.ColorHex }, cancellationToken);

        var daysInMonth = DateTime.DaysInMonth(request.Year, request.Month);
        var pending = new List<PendingTemplateDto>();

        foreach (var template in templates)
        {
            if (!wallets.TryGetValue(template.WalletId, out var wallet) || wallet.IsArchived)
            {
                continue;
            }

            var expectedNote = string.IsNullOrWhiteSpace(template.Note)
                ? template.Name.Trim()
                : template.Note.Trim();

            var alreadyRecorded = existingTransactions.Any(tx =>
                tx.WalletId == template.WalletId
                && tx.CategoryId == template.CategoryId
                && tx.Type == template.Type
                && string.Equals(tx.Note?.Trim(), expectedNote, StringComparison.OrdinalIgnoreCase));

            if (alreadyRecorded)
            {
                continue;
            }

            var cat = categories.GetValueOrDefault(template.CategoryId);
            var safeDay = Math.Min(template.DayOfMonth, daysInMonth);

            pending.Add(new PendingTemplateDto(
                template.Id,
                template.Name,
                template.Type,
                template.WalletId,
                wallet.Name,
                template.CategoryId,
                cat?.Name ?? "Danh mục không xác định",
                cat?.ColorHex,
                template.Amount,
                template.Note,
                template.DayOfMonth,
                new DateTime(request.Year, request.Month, safeDay)));
        }

        return pending;
    }
}