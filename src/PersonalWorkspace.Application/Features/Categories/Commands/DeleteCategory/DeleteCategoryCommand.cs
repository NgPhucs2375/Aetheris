using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Categories.Commands.DeleteCategory;

public sealed record DeleteCategoryCommand(Guid Id) : IRequest<Unit>;

public sealed class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteCategoryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _context.Categories.FindAsync([request.Id], cancellationToken)
                       ?? throw new BusinessRuleException(DomainErrorCode.EntityNotFound, $"Danh mục với ID {request.Id} không tồn tại.");

        var hasTransactions = await _context.Transactions.AnyAsync(
            t => !t.IsDeleted && t.CategoryId == request.Id,
            cancellationToken);

        if (hasTransactions)
        {
            throw new BusinessRuleException(
                DomainErrorCode.EntityInUse,
                "Không thể xóa danh mục đang có giao dịch phát sinh.");
        }

        var hasTemplates = await _context.LedgerTemplates.AnyAsync(
            tpl => tpl.CategoryId == request.Id,
            cancellationToken);

        if (hasTemplates)
        {
            throw new BusinessRuleException(
                DomainErrorCode.EntityInUse,
                "Không thể xóa danh mục đang được gắn với mẫu giao dịch định kỳ.");
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}