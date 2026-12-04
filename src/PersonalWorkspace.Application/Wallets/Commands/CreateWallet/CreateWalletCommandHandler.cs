using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Wallets.Commands.CreateWallet;

public sealed class CreateWalletCommandHandler : IRequestHandler<CreateWalletCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateWalletCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateWalletCommand request, CancellationToken cancellationToken)
    {
        var wallet = new Wallet
        {
            Name = request.Name.Trim(),
            Balance = request.Balance,
            Currency = request.Currency.ToUpperInvariant()
        };

        _context.Wallets.Add(wallet);
        await _context.SaveChangesAsync(cancellationToken);

        return wallet.Id;
    }
}
