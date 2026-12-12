// ArchiveWalletCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Wallets.Commands.ArchiveWallet;

public sealed class ArchiveWalletCommandValidator : AbstractValidator<ArchiveWalletCommand>
{
    public ArchiveWalletCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}