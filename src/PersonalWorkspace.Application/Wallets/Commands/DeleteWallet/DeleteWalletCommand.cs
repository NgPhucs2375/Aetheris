using MediatR;

namespace PersonalWorkspace.Application.Wallets.Commands.DeleteWallet;

public sealed record DeleteWalletCommand(Guid Id) : IRequest<Unit>;
