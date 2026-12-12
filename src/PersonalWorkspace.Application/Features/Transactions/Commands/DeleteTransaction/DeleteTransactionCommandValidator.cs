// DeleteTransactionCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Transactions.Commands.DeleteTransaction;

public sealed class DeleteTransactionCommandValidator : AbstractValidator<DeleteTransactionCommand>
{
    public DeleteTransactionCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}