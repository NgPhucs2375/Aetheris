// UpdateLedgerTemplateCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.UpdateLedgerTemplate;

public sealed record UpdateLedgerTemplateCommand(
    Guid Id,
    string Name,
    TransactionType Type,
    Guid WalletId,
    Guid CategoryId,
    decimal Amount,
    int DayOfMonth,
    string? Note = null) : IRequest<Unit>;

public sealed class UpdateLedgerTemplateCommandHandler : IRequestHandler<UpdateLedgerTemplateCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateLedgerTemplateCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateLedgerTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _context.LedgerTemplates.FindAsync([request.Id], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Mẫu sổ cái không tồn tại.");

        var normalizedName = request.Name.Trim();
        var otherNames = await _context.LedgerTemplates
            .AsNoTracking()
            .Where(t => t.Id != request.Id)
            .Select(t => t.Name)
            .ToListAsync(cancellationToken);

        if (otherNames.Any(n => string.Equals(n, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException(
                DomainErrorCode.DuplicateEntity,
                $"Mẫu sổ cái '{normalizedName}' đã tồn tại.");
        }

        var wallet = await _context.Wallets.FindAsync([request.WalletId], cancellationToken)
                     ?? throw new BusinessRuleException(
                         DomainErrorCode.EntityNotFound,
                         "Ví không tồn tại.");

        if (wallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Không thể gắn mẫu sổ cái vào ví đang lưu trữ.");
        }

        var category = await _context.Categories.FindAsync([request.CategoryId], cancellationToken)
                       ?? throw new BusinessRuleException(
                           DomainErrorCode.EntityNotFound,
                           "Danh mục không tồn tại.");

        if (category.Type != request.Type)
        {
            throw new BusinessRuleException(
                DomainErrorCode.TransactionTypeMismatch,
                "Loại mẫu sổ cái không khớp với loại của danh mục.");
        }

        template.Name = normalizedName;
        template.Type = request.Type;
        template.WalletId = wallet.Id;
        template.CategoryId = category.Id;
        template.Amount = request.Amount;
        template.DayOfMonth = request.DayOfMonth;
        template.Note = request.Note?.Trim();

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}