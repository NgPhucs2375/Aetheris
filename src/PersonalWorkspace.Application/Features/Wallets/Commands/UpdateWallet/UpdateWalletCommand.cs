using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Wallets.Commands.UpdateWallet;

public sealed record UpdateWalletCommand(
    Guid Id, 
    string Name, 
    string Currency) : IRequest<Unit>;

public sealed class UpdateWalletCommandHandler : IRequestHandler<UpdateWalletCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateWalletCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateWalletCommand request, CancellationToken cancellationToken)
    {
        var wallet = await _context.Wallets.FindAsync([request.Id], cancellationToken)
                     ?? throw new BusinessRuleException(
                        DomainErrorCode.EntityNotFound, "Ví không tồn tại.");

        if (wallet.IsArchived)
        {
            throw new BusinessRuleException(
                DomainErrorCode.WalletArchived,
                "Ví đang được lưu trữ. Hãy bỏ lưu trữ trước khi chỉnh sửa thông tin.");
        }

        var normalizedName = request.Name.Trim();
        var otherNames = await _context.Wallets
            .AsNoTracking()
            .Where(w => w.Id != request.Id)
            .Select(w => w.Name)
            .ToListAsync(cancellationToken);

        if (otherNames.Any(name => string.Equals(name, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException(
                DomainErrorCode.DuplicateEntity,
                $"Ví '{normalizedName}' đã tồn tại.");
        }

        var nextCurrency = request.Currency.Trim().ToUpperInvariant();
        if (!string.Equals(wallet.Currency, nextCurrency, StringComparison.OrdinalIgnoreCase))
        {
            var hasTransactions = await EntityFrameworkQueryableExtensions.AnyAsync(
                _context.Transactions,
                t => t.WalletId == request.Id,
                cancellationToken);

            if (wallet.Balance != 0m || hasTransactions)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.InvalidCurrencyConversion,
                    "Chỉ có thể đổi đơn vị tiền tệ khi ví có số dư bằng 0 và chưa phát sinh giao dịch.");
            }
        }

        wallet.Name = normalizedName;
        wallet.Currency = nextCurrency;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

