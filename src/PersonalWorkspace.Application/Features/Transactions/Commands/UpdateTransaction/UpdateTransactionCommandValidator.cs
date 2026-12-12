// UpdateTransactionCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Transactions.Commands.UpdateTransaction;

public sealed class UpdateTransactionCommandValidator : AbstractValidator<UpdateTransactionCommand>
{
    public UpdateTransactionCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0);
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.Note)
            .MaximumLength(1000)
            .When(command => command.Note is not null);
        RuleFor(command => command.Unit)
            .IsInEnum()
            .When(command => command.Unit.HasValue);
        RuleFor(command => command.RecurrenceInterval)
            .InclusiveBetween(1, 60)
            .When(command => command.IsRecurring);
        RuleFor(command => command)
            .Must(command => !command.IsRecurring || command.Unit.HasValue)
            .WithMessage("Giao dịch lặp lại cần chọn đơn vị chu kỳ.");
    }
}