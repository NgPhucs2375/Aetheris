using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Categories.Commands.UpdateCategory;

public sealed record UpdateCategoryCommand(
    Guid Id,
    string Name,
    decimal? MonthlyLimit,
    string? ColorHex) : IRequest<Unit>;

public sealed class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateCategoryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _context.Categories.FindAsync([request.Id], cancellationToken)
                       ?? throw new BusinessRuleException(DomainErrorCode.EntityNotFound, "Danh mục không tồn tại.");

        var normalizedName = request.Name.Trim();

        var existingNames = await _context.Categories
        .AsNoTracking()
        .Where(c => c.Id != request.Id && c.Type == category.Type)
        .Select(c => c.Name)
        .ToListAsync(cancellationToken);
        
        var duplicate = existingNames.Any(name =>
            string.Equals(name, normalizedName, StringComparison.OrdinalIgnoreCase));

        if (duplicate)
        {
            throw new BusinessRuleException(
                DomainErrorCode.DuplicateEntity,
                $"Danh mục '{normalizedName}' đã tồn tại trong nhóm này.");
        }

        category.Name = normalizedName;
        category.MonthlyLimit = category.Type == TransactionType.Expense ? request.MonthlyLimit : null;
        category.ColorHex = request.ColorHex;

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
