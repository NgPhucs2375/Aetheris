using MediatR;

namespace PersonalWorkspace.Application.Wallets.Queries.GetWallets;

public sealed record GetWalletsQuery : IRequest<IReadOnlyList<WalletDto>>;
