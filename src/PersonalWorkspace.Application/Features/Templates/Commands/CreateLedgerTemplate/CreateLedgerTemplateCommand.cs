// CreateLedgerTemplateCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.CreateLedgerTemplate;

public sealed record CreateLedgerTemplateCommand(
    string Name,
    TransactionType Type,
    Guid WalletId,
    Guid CategoryId,
    decimal Amount,
    int DayOfMonth = 1,
    string? Note = null) : IRequest<Guid>;

public sealed class CreateLedgerTemplateCommandHandler
    : IRequestHandler<CreateLedgerTemplateCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateLedgerTemplateCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateLedgerTemplateCommand request, CancellationToken cancellationToken)
    {
        var normalizedName = request.Name.Trim();
        var existingNames = await _context.LedgerTemplates
            .AsNoTracking()
            .Select(t => t.Name)
            .ToListAsync(cancellationToken);

        if (existingNames.Any(n => string.Equals(n, normalizedName, StringComparison.OrdinalIgnoreCase)))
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

        var template = new LedgerTemplate
        {
            Name = normalizedName,
            Type = request.Type,
            WalletId = wallet.Id,
            CategoryId = category.Id,
            Amount = request.Amount,
            DayOfMonth = request.DayOfMonth,
            Note = request.Note?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.LedgerTemplates.Add(template);
        await _context.SaveChangesAsync(cancellationToken);

        return template.Id;
    }
}