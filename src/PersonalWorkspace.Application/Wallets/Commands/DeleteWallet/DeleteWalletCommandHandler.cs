using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Wallets.Commands.DeleteWallet;

public sealed class DeleteWalletCommandHandler : IRequestHandler<DeleteWalletCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteWalletCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteWalletCommand request, CancellationToken cancellationToken)
    {
        var wallet = await _context.Wallets.FindAsync([request.Id], cancellationToken)
                     ?? throw new DomainException("Ví không tồn tại.");

        var hasTransactions = await _context.Transactions
            .AsNoTracking()
            .AnyAsync(transaction => transaction.WalletId == request.Id, cancellationToken);

        if (hasTransactions)
        {
            throw new DomainException(
                "Ví đã có giao dịch nên không thể xóa. Hãy dùng \"Lưu trữ\" để ẩn ví này.");
        }

        _context.Wallets.Remove(wallet);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
