using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Wallets.Commands.AdjustWalletBalance;

public sealed record AdjustWalletBalanceCommand(
    Guid WalletId,
    decimal ActualBalance,
    string? Note = null) : IRequest<Guid?>;

public sealed class AdjustWalletBalanceCommandHandler : IRequestHandler<AdjustWalletBalanceCommand, Guid?>
{
    private readonly IApplicationDbContext _context;

    public AdjustWalletBalanceCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid?> Handle(AdjustWalletBalanceCommand request, CancellationToken cancellationToken)
    {
        var wallet = await _context.Wallets.FindAsync([request.WalletId], cancellationToken)
                     ?? throw new BusinessRuleException(
                         DomainErrorCode.EntityNotFound,
                         "Ví không tồn tại.");

        if (wallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Không thể điều chỉnh số dư cho ví đang lưu trữ.");
        }

        var delta = request.ActualBalance - wallet.Balance;
        if (delta == 0m)
        {
            return null;
        }

        var transactionType = delta > 0m ? TransactionType.Income : TransactionType.Expense;
        var adjustmentAmount = Math.Abs(delta);
        var categoryId = await GetOrCreateSystemCategoryAsync(
            "Điều chỉnh số dư",
            transactionType,
            "#64748B",
            cancellationToken);

        wallet.Balance = request.ActualBalance;

        var transaction = new Transaction
        {
            WalletId = wallet.Id,
            CategoryId = categoryId,
            Amount = adjustmentAmount,
            Type = transactionType,
            TransactionDate = DateTime.UtcNow,
            Note = string.IsNullOrWhiteSpace(request.Note)
                ? $"Điều chỉnh số dư ví {wallet.Name}"
                : request.Note.Trim(),
            IsAdjustment = true
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }

    private async Task<Guid> GetOrCreateSystemCategoryAsync(
        string name,
        TransactionType type,
        string colorHex,
        CancellationToken cancellationToken)
    {
        var categories = await _context.Categories
            .Where(c => c.Type == type)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync(cancellationToken);

        var existing = categories.FirstOrDefault(c =>
            string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            return existing.Id;
        }

        var category = new Category
        {
            Name = name,
            Type = type,
            ColorHex = colorHex
        };

        _context.Categories.Add(category);
        return category.Id;
    }
}