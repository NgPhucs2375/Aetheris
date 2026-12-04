using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Wallets.Commands.UpdateWallet;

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
                     ?? throw new DomainException("Ví không tồn tại.");

        wallet.Name = request.Name.Trim();
        wallet.Currency = request.Currency.ToUpperInvariant();
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}

public sealed class ArchiveWalletCommandHandler : IRequestHandler<ArchiveWalletCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public ArchiveWalletCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(ArchiveWalletCommand request, CancellationToken cancellationToken)
    {
        var wallet = await _context.Wallets.FindAsync([request.Id], cancellationToken)
                     ?? throw new DomainException("Ví không tồn tại.");

        wallet.IsArchived = request.Archived;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
