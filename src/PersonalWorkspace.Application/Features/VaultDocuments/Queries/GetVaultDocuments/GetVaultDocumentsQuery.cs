using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultDocuments;

    public sealed record GetVaultDocumentsQuery(
        string? Folder = null,
        DocumentStatus? Status = null,
        bool IncludePurged = false) : IRequest<IReadOnlyList<VaultDocumentDto>>;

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

            var query = _context.VaultDocuments.AsNoTracking();

            if (!request.IncludePurged)
            {
                query = query.Where(d => d.Status != DocumentStatus.Purged);
            }

            if (request.Status.HasValue)
            {
                query = query.Where(d => d.Status == request.Status.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Folder))
            {
                var folder = request.Folder.Trim();
                query = query.Where(d => d.Folder == folder);
            }

            return await query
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
