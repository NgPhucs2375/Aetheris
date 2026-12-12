using FluentValidation;

namespace PersonalWorkspace.Application.Templates.Commands.ApplyLedgerTemplate;

public sealed class ApplyTemplateCommandValidator : AbstractValidator<ApplyTemplateCommand>
{
    public ApplyTemplateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9998)
            .When(x => x.Year.HasValue);
        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue);
        RuleFor(x => x.OverrideAmount)
            .GreaterThan(0)
            .When(x => x.OverrideAmount.HasValue);
    }
}