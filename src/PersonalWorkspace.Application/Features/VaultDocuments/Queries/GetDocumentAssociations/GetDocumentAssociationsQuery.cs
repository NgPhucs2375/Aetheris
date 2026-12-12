using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.GetDocumentAssociations;

public sealed record GetDocumentAssociationsQuery(Guid Id) : IRequest<DocumentAssociationsDto>;

public sealed class GetDocumentAssociationsQueryHandler
    : IRequestHandler<GetDocumentAssociationsQuery, DocumentAssociationsDto>
{
    private readonly IApplicationDbContext _context;

    public GetDocumentAssociationsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DocumentAssociationsDto> Handle(
        GetDocumentAssociationsQuery request,
        CancellationToken cancellationToken)
    {
        var document = await _context.VaultDocuments
                           .AsNoTracking()
                           .Where(d => d.Id == request.Id)
                           .Select(d => new { d.Id, d.Title })
                           .FirstOrDefaultAsync(cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Tài liệu không tồn tại.");

        var linkedTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted && t.AttachmentDocId == request.Id)
            .OrderByDescending(t => t.TransactionDate)
            .Select(t => new LinkedTransactionDto(
                t.Id,
                t.Amount,
                t.Type,
                t.TransactionDate,
                t.Note))
            .ToListAsync(cancellationToken);

        var linkedTasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted && t.DocumentId == request.Id)
            .OrderBy(t => t.DueDate)
            .Select(t => new LinkedTaskDto(
                t.Id,
                t.Title,
                t.Status,
                t.DueDate))
            .ToListAsync(cancellationToken);

        return new DocumentAssociationsDto(
            document.Id,
            document.Title,
            linkedTransactions,
            linkedTasks);
    }
}