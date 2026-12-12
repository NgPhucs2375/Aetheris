using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Wallets.Commands.CreateWallet;

public sealed record CreateWalletCommand(
    string Name, 
    decimal Balance, 
    string Currency = "VND"): IRequest<Guid>;

public sealed class CreateWalletCommandHandler : IRequestHandler<CreateWalletCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateWalletCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateWalletCommand request, CancellationToken cancellationToken)
    {
        var normalizedName = request.Name.Trim();

        var exisitingNames = await _context.Wallets
            .AsNoTracking()
            .Select(w => w.Name)
            .ToListAsync(cancellationToken);

        if (exisitingNames.Any(name => string.Equals(name, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException(
                DomainErrorCode.DuplicateEntity,
                $"Ví '{normalizedName}' đã tồn tại."
            );
        }

        var wallet = new Wallet
        {
            Name = normalizedName,
            Balance = request.Balance,
            Currency = request.Currency.Trim().ToUpperInvariant()
        };

        _context.Wallets.Add(wallet);
        await _context.SaveChangesAsync(cancellationToken);

        return wallet.Id;
    }
}
