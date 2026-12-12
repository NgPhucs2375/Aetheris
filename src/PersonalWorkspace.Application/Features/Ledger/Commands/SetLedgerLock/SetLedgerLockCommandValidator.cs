// SetLedgerLockCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Ledger.Commands.SetLedgerLock;

public sealed class SetLedgerLockCommandValidator : AbstractValidator<SetLedgerLockCommand>
{
    public SetLedgerLockCommandValidator()
    {
        RuleFor(x => x.LockedMonth)
            .MaximumLength(7)
            .When(x => x.LockedMonth is not null);
    }
}