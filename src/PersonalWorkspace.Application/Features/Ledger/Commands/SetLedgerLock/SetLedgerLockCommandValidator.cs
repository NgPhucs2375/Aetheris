// SetLedgerLockCommandValidator.cs
using System.Globalization;
using FluentValidation;

namespace PersonalWorkspace.Application.Ledger.Commands.SetLedgerLock;

public sealed class SetLedgerLockCommandValidator : AbstractValidator<SetLedgerLockCommand>
{
    public SetLedgerLockCommandValidator()
    {
        RuleFor(x => x.LockedMonth)
            .Must(value => value is null
                           || DateTime.TryParseExact(
                               value,
                               "yyyy-MM",
                               CultureInfo.InvariantCulture,
                               DateTimeStyles.None,
                               out _))
            .WithMessage("Kỳ chốt sổ phải theo định dạng yyyy-MM hợp lệ.")
            .When(x => x.LockedMonth is not null);
    }
}