using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultDocuments;

public sealed record GetVaultDocumentsQuery : IRequest<IReadOnlyList<VaultDocumentDto>>;

public sealed class GetVaultDocumentsQueryHandler
    : IRequestHandler<GetVaultDocumentsQuery, IReadOnlyList<VaultDocumentDto>>
{
    private readonly IApplicationDbContext _context;

    public GetVaultDocumentsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<VaultDocumentDto>> Handle(
        GetVaultDocumentsQuery request,
        CancellationToken cancellationToken)
    {
        return await _context.VaultDocuments
            .AsNoTracking()
            .OrderByDescending(document => document.CreatedAt)
            .Select(document => new VaultDocumentDto(
                document.Id,
                document.Title,
                document.OriginalFileName,
                document.OriginalSizeBytes,
                document.EncryptedSizeBytes,
                document.Tags,
                document.Status,
                document.CreatedAt,
                document.Folder,
                document.ContentType,
                document.Version))
            .ToListAsync(cancellationToken);
    }
}
