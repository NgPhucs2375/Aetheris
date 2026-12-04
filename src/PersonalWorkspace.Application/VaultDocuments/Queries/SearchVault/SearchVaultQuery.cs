using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.SearchVault;

public sealed record VaultSearchResult(Guid Id, string Title, string? Folder, string? Tags, int Status, string? Snippet);

public sealed record SearchVaultQuery(string Query) : IRequest<IReadOnlyList<VaultSearchResult>>;

public sealed class SearchVaultQueryHandler : IRequestHandler<SearchVaultQuery, IReadOnlyList<VaultSearchResult>>
{
    private readonly IApplicationDbContext _context;

    public SearchVaultQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<VaultSearchResult>> Handle(SearchVaultQuery request, CancellationToken cancellationToken)
    {
        var keyword = request.Query.Trim();
        if (keyword.Length == 0)
        {
            return [];
        }

        var documents = await _context.VaultDocuments
            .AsNoTracking()
            .Where(document => document.Status != Domain.Enums.DocumentStatus.Purged)
            .Where(document =>
                EF.Functions.Like(document.Title, $"%{keyword}%") ||
                (document.Tags != null && EF.Functions.Like(document.Tags, $"%{keyword}%")) ||
                (document.Folder != null && EF.Functions.Like(document.Folder, $"%{keyword}%")) ||
                (document.ExtractedText != null && EF.Functions.Like(document.ExtractedText, $"%{keyword}%")))
            .OrderBy(document => document.Title)
            .Take(50)
            .Select(document => new VaultSearchResult(
                document.Id,
                document.Title,
                document.Folder,
                document.Tags,
                (int)document.Status,
                document.ExtractedText))
            .ToListAsync(cancellationToken);

        return documents
            .Select(document => BuildSnippet(document, keyword))
            .ToList();
    }

    private static VaultSearchResult BuildSnippet(VaultSearchResult document, string keyword)
    {
        var text = document.Snippet ?? string.Empty;
        if (text.Length == 0)
        {
            return document with { Snippet = null };
        }

        var index = text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return document with { Snippet = null };
        }

        var start = Math.Max(0, index - 60);
        var length = Math.Min(text.Length - start, 160);
        return document with { Snippet = text.Substring(start, length) };
    }
}
