using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Wallets.Commands.ArchiveWallet;

public sealed record ArchiveWalletCommand(
    Guid Id, 
    bool Archived) : IRequest<Unit>;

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
                     ?? throw new BusinessRuleException(
                        DomainErrorCode.EntityNotFound, 
                        "Ví không tồn tại.");

        wallet.IsArchived = request.Archived;
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}