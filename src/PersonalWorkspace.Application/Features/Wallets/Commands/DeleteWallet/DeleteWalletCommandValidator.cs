// DeleteWalletCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Wallets.Commands.DeleteWallet;

public sealed class DeleteWalletCommandValidator : AbstractValidator<DeleteWalletCommand>
{
    public DeleteWalletCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}