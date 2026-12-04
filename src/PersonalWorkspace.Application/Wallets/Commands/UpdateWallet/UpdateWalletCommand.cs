using MediatR;

namespace PersonalWorkspace.Application.Wallets.Commands.UpdateWallet;

public sealed record UpdateWalletCommand(Guid Id, string Name, string Currency) : IRequest<Unit>;

public sealed record ArchiveWalletCommand(Guid Id, bool Archived) : IRequest<Unit>;
