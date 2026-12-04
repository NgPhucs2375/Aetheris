using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.Wallets.Queries.GetWallets;

public sealed class GetWalletsQueryHandler : IRequestHandler<GetWalletsQuery, IReadOnlyList<WalletDto>>
{
    private readonly IApplicationDbContext _context;

    public GetWalletsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<WalletDto>> Handle(GetWalletsQuery request, CancellationToken cancellationToken)
    {
        return await _context.Wallets
            .AsNoTracking()
            .OrderBy(wallet => wallet.Name)
            .Select(wallet => new WalletDto(wallet.Id, wallet.Name, wallet.Balance, wallet.Currency, wallet.IsArchived))
            .ToListAsync(cancellationToken);
    }
}
