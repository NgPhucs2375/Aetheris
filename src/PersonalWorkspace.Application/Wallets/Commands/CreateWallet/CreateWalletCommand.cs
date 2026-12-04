using MediatR;

namespace PersonalWorkspace.Application.Wallets.Commands.CreateWallet;

public sealed record CreateWalletCommand(string Name, decimal Balance, string Currency = "VND")
    : IRequest<Guid>;
