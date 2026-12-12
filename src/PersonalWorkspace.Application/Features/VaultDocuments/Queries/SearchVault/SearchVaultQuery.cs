using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.SearchVault;


public sealed record SearchVaultQuery(string Query) : IRequest<IReadOnlyList<VaultSearchResultDto>>;

public sealed class SearchVaultQueryHandler : IRequestHandler<SearchVaultQuery, IReadOnlyList<VaultSearchResultDto>>
{
    private readonly IApplicationDbContext _context;

    public SearchVaultQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<VaultSearchResultDto>> Handle(SearchVaultQuery request, CancellationToken cancellationToken)
    {
        var keyword = request.Query.Trim();
        if (keyword.Length == 0)
        {
            return [];
        }

        var escaped = keyword
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        var pattern = $"%{escaped}%";

        var documents = await _context.VaultDocuments
            .AsNoTracking()
            .Where(document => document.Status != Domain.Enums.DocumentStatus.Purged)
            .Where(document =>
                EF.Functions.Like(document.Title, pattern, "\\") ||
                (document.Tags != null && EF.Functions.Like(document.Tags, pattern, "\\")) ||
                (document.Folder != null && EF.Functions.Like(document.Folder, pattern, "\\")) ||
                (document.ExtractedText != null && EF.Functions.Like(document.ExtractedText, pattern, "\\")))
            .OrderBy(document => document.Title)
            .Take(50)
            .Select(document => new VaultSearchResultDto(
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

    private static VaultSearchResultDto BuildSnippet(VaultSearchResultDto document, string keyword)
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
