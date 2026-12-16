using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed record UpdateDocumentCommand(
    Guid Id,
    string Title,
    string? Tags,
    string? Folder = null) : IRequest<Unit>;

public sealed class UpdateDocumentCommandHandler : IRequestHandler<UpdateDocumentCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateDocumentCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _context.VaultDocuments.FindAsync([request.Id], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Tài liệu không tồn tại.");

        document.Title = request.Title.Trim();
        document.Tags = request.Tags;
        document.Folder = request.Folder?.Trim() is { Length: > 0 } folder ? folder : null;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}