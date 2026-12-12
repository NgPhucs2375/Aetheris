using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Wallets.Queries.GetWallets;

public sealed record GetWalletsQuery(bool IncludeArchived = true) : IRequest<IReadOnlyList<WalletDto>>;

public sealed class GetWalletsQueryHandler : IRequestHandler<GetWalletsQuery, IReadOnlyList<WalletDto>>
{
    private readonly IApplicationDbContext _context;

    public GetWalletsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<WalletDto>> Handle(
        GetWalletsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.Wallets.AsNoTracking();

        if (!request.IncludeArchived)
        {
            query = query.Where(wallet => !wallet.IsArchived);
        }

        return await query
            .OrderBy(wallet => wallet.IsArchived)
            .ThenBy(wallet => wallet.Name)
            .Select(wallet => new WalletDto(
                wallet.Id,
                wallet.Name,
                wallet.Balance,
                wallet.Currency,
                wallet.IsArchived))
            .ToListAsync(cancellationToken);
    }
}