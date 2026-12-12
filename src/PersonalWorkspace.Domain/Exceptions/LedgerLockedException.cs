using PersonalWorkspace.Domain.Enums.Exceptions;

namespace PersonalWorkspace.Domain.Exceptions;

public sealed class LedgerLockedException : DomainException
{
    public int Year { get; }
    public int Month { get; }

    public LedgerLockedException(int year, int month)
        : base(
            DomainErrorCode.LedgerMonthLocked,
            $"Ledger for {month:D2}/{year} is locked. Enable adjustment flag to modify.")
    {
        Year = year;
        Month = month;
    }
}