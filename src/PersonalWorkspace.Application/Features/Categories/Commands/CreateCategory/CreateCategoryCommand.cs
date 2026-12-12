using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Categories.Commands.CreateCategory;

public sealed record CreateCategoryCommand(
    string Name,
    TransactionType Type,
    decimal? MonthlyLimit,
    string? ColorHex) : IRequest<Guid>;

public sealed class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateCategoryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var normalizedName = request.Name.Trim();

        var exists = await _context.Categories.AnyAsync(
            c => c.Type == request.Type && c.Name.ToLower() == normalizedName.ToLower(),
            cancellationToken
        );

        if (exists)
        {
            throw new BusinessRuleException(
                DomainErrorCode.DuplicateEntity,
                $"Danh mục '{normalizedName}' đã tồn tại trong nhóm này."
            );
        }

        var category = new Category
        {
            Name = normalizedName,
            Type = request.Type,
            MonthlyLimit = request.Type == TransactionType.Expense ? request.MonthlyLimit : null,
            ColorHex = request.ColorHex
        };
        
        _context.Categories.Add(category);
        await _context.SaveChangesAsync(cancellationToken);

        return category.Id;
    }
}