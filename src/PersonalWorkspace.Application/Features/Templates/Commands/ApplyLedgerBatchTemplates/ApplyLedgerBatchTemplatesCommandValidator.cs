using FluentValidation;

namespace PersonalWorkspace.Application.Templates.Commands.ApplyLedgerBatchTemplates;

public sealed class ApplyLedgerBatchTemplatesCommandValidator : AbstractValidator<ApplyLedgerBatchTemplatesCommand>
{
    public ApplyLedgerBatchTemplatesCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9998)
            .When(x => x.Year.HasValue);

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue);

        RuleForEach(x => x.TemplateIds)
            .NotEmpty()
            .When(x => x.TemplateIds is not null);
    }
}