using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Ledger.Commands.SetLedgerLock;

public sealed record SetLedgerLockCommand(string? LockedMonth) : IRequest<string?>;

public sealed class SetLedgerLockCommandHandler : IRequestHandler<SetLedgerLockCommand, string?>
{
    private readonly IApplicationDbContext _context;

    public SetLedgerLockCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<string?> Handle(SetLedgerLockCommand request, CancellationToken cancellationToken)
    {
        if (request.LockedMonth is null)
        {
            await WorkspaceSettings.SetLedgerLockedMonthAsync(_context, null, cancellationToken);
            return null;
        }

        var month = request.LockedMonth.Trim();
        if (!DateTime.TryParseExact(month, "yyyy-MM", null, System.Globalization.DateTimeStyles.None, out var firstDay))
        {
            throw new DomainException("Tháng chốt sổ phải có dạng yyyy-MM (VD: 2026-12).");
        }

        if (firstDay > new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1))
        {
            throw new DomainException("Không thể chốt sổ tháng trong tương lai.");
        }

        await WorkspaceSettings.SetLedgerLockedMonthAsync(_context, month, cancellationToken);
        return month;
    }
}
