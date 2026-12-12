using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.Ledger.Queries.GetLedgerLockState;

public sealed record LedgerLockStateDto(string? LockedMonth, DateTime? LockedUntil);

public sealed record GetLedgerLockStateQuery : IRequest<LedgerLockStateDto>;

public sealed class GetLedgerLockStateQueryHandler : IRequestHandler<GetLedgerLockStateQuery, LedgerLockStateDto>
{
    private readonly IApplicationDbContext _context;

    public GetLedgerLockStateQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<LedgerLockStateDto> Handle(GetLedgerLockStateQuery request, CancellationToken cancellationToken)
    {
        var lockedUntil = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        var lockedMonth = lockedUntil is null ? null : lockedUntil.Value.ToString("yyyy-MM");
        return new LedgerLockStateDto(lockedMonth, lockedUntil);
    }
}
