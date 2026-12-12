// UpdateLedgerTemplateCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Templates.Commands.UpdateLedgerTemplate;

public sealed class UpdateLedgerTemplateCommandValidator : AbstractValidator<UpdateLedgerTemplateCommand>
{
    public UpdateLedgerTemplateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.WalletId).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.DayOfMonth).InclusiveBetween(1, 31);
        RuleFor(x => x.Note).MaximumLength(500).When(x => x.Note is not null);
    }
}