using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultSummary;

public sealed record GetVaultSummaryQuery : IRequest<VaultSummaryDto>;

public sealed class GetVaultSummaryQueryHandler : IRequestHandler<GetVaultSummaryQuery, VaultSummaryDto>
{
    private readonly IApplicationDbContext _context;

    public GetVaultSummaryQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<VaultSummaryDto> Handle(
        GetVaultSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var isConfigured = await _context.SystemSettings
            .AsNoTracking()
            .AnyAsync(s => s.Key == "MasterKeyVerifier", cancellationToken);

        var documents = await _context.VaultDocuments
            .AsNoTracking()
            .Select(d => new
            {
                d.Status,
                d.OriginalSizeBytes,
                d.EncryptedSizeBytes,
                d.Folder
            })
            .ToListAsync(cancellationToken);

        var securedCount = documents.Count(d => d.Status == DocumentStatus.Secured);
        var archivedCount = documents.Count(d => d.Status == DocumentStatus.Archived);
        var purgedCount = documents.Count(d => d.Status == DocumentStatus.Purged);

        var activeDocs = documents
            .Where(d => d.Status != DocumentStatus.Purged)
            .ToList();

        var totalOriginalBytes = activeDocs.Sum(d => d.OriginalSizeBytes);
        var totalEncryptedBytes = activeDocs.Sum(d => d.EncryptedSizeBytes);

        var folders = activeDocs
            .Where(d => !string.IsNullOrWhiteSpace(d.Folder))
            .GroupBy(d => d.Folder!.Trim(), StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key)
            .Select(g => new VaultFolderStatDto(g.First().Folder!.Trim(), g.Count()))
            .ToList();

        return new VaultSummaryDto(
            isConfigured,
            activeDocs.Count,
            securedCount,
            archivedCount,
            purgedCount,
            totalOriginalBytes,
            totalEncryptedBytes,
            folders);
    }
}