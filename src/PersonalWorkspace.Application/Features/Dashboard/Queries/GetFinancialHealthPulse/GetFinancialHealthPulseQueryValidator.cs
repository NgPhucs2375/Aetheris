using FluentValidation;

namespace PersonalWorkspace.Application.Dashboard.Queries.GetFinancialHealthPulse;

public sealed class GetFinancialHealthPulseQueryValidator : AbstractValidator<GetFinancialHealthPulseQuery>
{
    public GetFinancialHealthPulseQueryValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9998)
            .When(x => x.Year.HasValue);

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .When(x => x.Month.HasValue);
    }
}