using FluentValidation;

namespace PersonalWorkspace.Application.Transactions.Commands.CreateTransaction;

public sealed class CreateTransactionCommandValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionCommandValidator()
    {
        RuleFor(command => command.WalletId).NotEmpty();
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.Amount).GreaterThan(0);
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.Note).MaximumLength(1000);
        RuleFor(command => command.RecurrenceUnit)
            .Must(unit => unit is null or "daily" or "weekly" or "monthly" or "yearly")
            .WithMessage("Chu kỳ lặp không hợp lệ.");
        RuleFor(command => command.RecurrenceInterval)
            .InclusiveBetween(1, 60)
            .When(command => command.IsRecurring);
        RuleFor(command => command)
            .Must(command => !command.IsRecurring || command.RecurrenceUnit is not null)
            .WithMessage("Giao dịch lặp lại cần chọn chu kỳ.");
    }
}
