using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Templates.Queries.GetTemplates;

public sealed record LedgerTemplateDto(
    Guid Id,
    string Name,
    TransactionType Type,
    Guid WalletId,
    string WalletName,
    Guid CategoryId,
    string CategoryName,
    decimal Amount,
    string? Note,
    int DayOfMonth);

public sealed record GetTemplatesQuery : IRequest<IReadOnlyList<LedgerTemplateDto>>;

public sealed class GetTemplatesQueryHandler : IRequestHandler<GetTemplatesQuery, IReadOnlyList<LedgerTemplateDto>>
{
    private readonly IApplicationDbContext _context;

    public GetTemplatesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<LedgerTemplateDto>> Handle(
        GetTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        return await _context.LedgerTemplates
            .AsNoTracking()
            .OrderBy(template => template.CreatedAt)
            .Select(template => new LedgerTemplateDto(
                template.Id,
                template.Name,
                template.Type,
                template.WalletId,
                _context.Wallets.Where(wallet => wallet.Id == template.WalletId).Select(wallet => wallet.Name).FirstOrDefault() ?? "?",
                template.CategoryId,
                _context.Categories.Where(category => category.Id == template.CategoryId).Select(category => category.Name).FirstOrDefault() ?? "?",
                template.Amount,
                template.Note,
                template.DayOfMonth))
            .ToListAsync(cancellationToken);
    }
}
