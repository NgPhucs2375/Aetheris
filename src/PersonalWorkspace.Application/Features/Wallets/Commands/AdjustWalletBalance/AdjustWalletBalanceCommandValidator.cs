using FluentValidation;

namespace PersonalWorkspace.Application.Wallets.Commands.AdjustWalletBalance;

public sealed class AdjustWalletBalanceCommandValidator : AbstractValidator<AdjustWalletBalanceCommand>
{
    public AdjustWalletBalanceCommandValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.ActualBalance).GreaterThanOrEqualTo(0);
        RuleFor(command => command.Note)
            .MaximumLength(500)
            .When(command => command.Note is not null);
    }
}