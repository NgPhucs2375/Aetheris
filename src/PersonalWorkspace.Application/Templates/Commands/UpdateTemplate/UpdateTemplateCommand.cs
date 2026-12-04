using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.UpdateTemplate;

public sealed record UpdateTemplateCommand(
    Guid Id,
    string Name,
    Guid WalletId,
    Guid CategoryId,
    decimal Amount,
    string? Note,
    int DayOfMonth) : IRequest<Unit>;

public sealed class UpdateTemplateCommandHandler : IRequestHandler<UpdateTemplateCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateTemplateCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _context.LedgerTemplates.FindAsync([request.Id], cancellationToken)
                       ?? throw new DomainException("Mẫu không tồn tại.");

        if (await _context.Wallets.FindAsync([request.WalletId], cancellationToken) is null)
        {
            throw new DomainException("Ví không tồn tại.");
        }

        var category = await _context.Categories.FindAsync([request.CategoryId], cancellationToken)
                       ?? throw new DomainException("Danh mục không tồn tại.");

        if (category.Type != template.Type)
        {
            throw new DomainException("Loại giao dịch không khớp với danh mục.");
        }

        template.Name = request.Name.Trim();
        template.WalletId = request.WalletId;
        template.CategoryId = request.CategoryId;
        template.Amount = request.Amount;
        template.Note = request.Note;
        template.DayOfMonth = request.DayOfMonth;

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
