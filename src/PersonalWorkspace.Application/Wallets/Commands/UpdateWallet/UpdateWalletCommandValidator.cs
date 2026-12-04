using FluentValidation;

namespace PersonalWorkspace.Application.Wallets.Commands.UpdateWallet;

public sealed class UpdateWalletCommandValidator : AbstractValidator<UpdateWalletCommand>
{
    public UpdateWalletCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Currency).NotEmpty().Length(3, 8);
    }
}
