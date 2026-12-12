using FluentValidation;

namespace PersonalWorkspace.Application.Wallets.Commands.TransferBetweenWallets;

public sealed class TransferBetweenWalletsCommandValidator : AbstractValidator<TransferBetweenWalletsCommand>
{
    public TransferBetweenWalletsCommandValidator()
    {
        RuleFor(command => command.SourceWalletId).NotEmpty();
        RuleFor(command => command.DestinationWalletId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0);
        RuleFor(command => command.ExchangeRate)
            .GreaterThan(0)
            .When(command => command.ExchangeRate.HasValue);
        RuleFor(command => command.Note)
            .MaximumLength(500)
            .When(command => command.Note is not null);
    }
}