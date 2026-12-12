using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Wallets.Commands.TransferBetweenWallets;

public sealed record TransferBetweenWalletsCommand(
    Guid SourceWalletId,
    Guid DestinationWalletId,
    decimal Amount,
    decimal? ExchangeRate = null,
    DateTime? TransactionDate = null,
    string? Note = null) : IRequest<Unit>;

public sealed class TransferBetweenWalletsCommandHandler : IRequestHandler<TransferBetweenWalletsCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public TransferBetweenWalletsCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(TransferBetweenWalletsCommand request, CancellationToken cancellationToken)
    {
        if (request.SourceWalletId == request.DestinationWalletId)
        {
            throw new BusinessRuleException(
                DomainErrorCode.SameWalletTransfer,
                "Ví nguồn và ví đích không được trùng nhau.");
        }

        var sourceWallet = await _context.Wallets.FindAsync([request.SourceWalletId], cancellationToken)
                           ?? throw new BusinessRuleException(
                               DomainErrorCode.EntityNotFound,
                               "Ví nguồn không tồn tại.");

        var destinationWallet = await _context.Wallets.FindAsync([request.DestinationWalletId], cancellationToken)
                                ?? throw new BusinessRuleException(
                                    DomainErrorCode.EntityNotFound,
                                    "Ví đích không tồn tại.");

        if (sourceWallet.IsArchived || destinationWallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Không thể chuyển tiền với ví đang ở trạng thái lưu trữ.");
        }

        if (sourceWallet.Balance < request.Amount)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InsufficientBalance,
                $"Số dư ví '{sourceWallet.Name}' không đủ để thực hiện giao dịch.");
        }

        var sameCurrency = string.Equals(
            sourceWallet.Currency,
            destinationWallet.Currency,
            StringComparison.OrdinalIgnoreCase);

        decimal destinationAmount;
        if (sameCurrency)
        {
            destinationAmount = request.Amount;
        }
        else
        {
            if (request.ExchangeRate is null or <= 0m)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.InvalidCurrencyConversion,
                    $"Cần cung cấp tỷ giá quy đổi hợp lệ từ {sourceWallet.Currency} sang {destinationWallet.Currency}.");
            }

            destinationAmount = Math.Round(request.Amount * request.ExchangeRate.Value, 2);
        }

        var occurredAt = (request.TransactionDate ?? DateTime.UtcNow).ToUniversalTime();

        var expenseCategoryId = await GetOrCreateTransferCategoryAsync(TransactionType.Expense, cancellationToken);
        var incomeCategoryId = await GetOrCreateTransferCategoryAsync(TransactionType.Income, cancellationToken);

        sourceWallet.Balance -= request.Amount;
        destinationWallet.Balance += destinationAmount;

        var baseNote = string.IsNullOrWhiteSpace(request.Note)
            ? $"Chuyển tiền: {sourceWallet.Name} -> {destinationWallet.Name}"
            : request.Note.Trim();

        var outTransaction = new Transaction
        {
            WalletId = sourceWallet.Id,
            CategoryId = expenseCategoryId,
            Amount = request.Amount,
            Type = TransactionType.Expense,
            TransactionDate = occurredAt,
            Note = baseNote
        };

        var inTransaction = new Transaction
        {
            WalletId = destinationWallet.Id,
            CategoryId = incomeCategoryId,
            Amount = destinationAmount,
            Type = TransactionType.Income,
            TransactionDate = occurredAt,
            Note = baseNote
        };

        _context.Transactions.AddRange(outTransaction, inTransaction);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }

    private async Task<Guid> GetOrCreateTransferCategoryAsync(
        TransactionType type,
        CancellationToken cancellationToken)
    {
        const string categoryName = "Chuyển khoản nội bộ";

        var categories = await _context.Categories
            .Where(c => c.Type == type)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync(cancellationToken);

        var existing = categories.FirstOrDefault(c =>
            string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            return existing.Id;
        }

        var category = new Category
        {
            Name = categoryName,
            Type = type,
            ColorHex = "#0EA5E9"
        };

        _context.Categories.Add(category);
        return category.Id;
    }
}