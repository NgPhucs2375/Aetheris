using FluentValidation;

namespace PersonalWorkspace.Application.Transactions.Commands.ExecuteRecurringTransaction;

public sealed class ExecuteRecurringTransactionCommandValidator
    : AbstractValidator<ExecuteRecurringTransactionCommand>
{
    public ExecuteRecurringTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId).NotEmpty();
    }
}