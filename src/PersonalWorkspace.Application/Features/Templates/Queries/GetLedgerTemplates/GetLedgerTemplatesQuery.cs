using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Templates.Queries.GetLedgerTemplates;

public sealed record GetLedgerTemplatesQuery : IRequest<IReadOnlyList<LedgerTemplateDto>>;

public sealed class GetLedgerTemplatesQueryHandler
    : IRequestHandler<GetLedgerTemplatesQuery, IReadOnlyList<LedgerTemplateDto>>
{
    private readonly IApplicationDbContext _context;

    public GetLedgerTemplatesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<LedgerTemplateDto>> Handle(
        GetLedgerTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var templates = await _context.LedgerTemplates
            .AsNoTracking()
            .OrderBy(t => t.DayOfMonth)
            .ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);

        var wallets = await _context.Wallets
            .AsNoTracking()
            .ToDictionaryAsync(w => w.Id, w => w.Name, cancellationToken);

        var categories = await _context.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => new { c.Name, c.ColorHex }, cancellationToken);

        return templates.Select(t =>
        {
            var cat = categories.GetValueOrDefault(t.CategoryId);
            return new LedgerTemplateDto(
                t.Id,
                t.Name,
                t.Type,
                t.WalletId,
                wallets.GetValueOrDefault(t.WalletId, "Ví không xác định"),
                t.CategoryId,
                cat?.Name ?? "Danh mục không xác định",
                cat?.ColorHex,
                t.Amount,
                t.Note,
                t.DayOfMonth);
        }).ToList();
    }
}