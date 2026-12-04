using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Categories.Commands.UpdateCategory;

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
                       ?? throw new DomainException("Danh mục không tồn tại.");

        category.Name = request.Name.Trim();
        category.MonthlyLimit = category.Type == TransactionType.Expense ? request.MonthlyLimit : null;
        category.ColorHex = request.ColorHex;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
