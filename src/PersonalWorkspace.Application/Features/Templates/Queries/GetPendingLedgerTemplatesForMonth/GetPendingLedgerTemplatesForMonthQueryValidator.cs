using FluentValidation;

namespace PersonalWorkspace.Application.Templates.Queries.GetPendingLedgerTemplatesForMonth;

public sealed class GetPendingLedgerTemplatesForMonthQueryValidator : AbstractValidator<GetPendingLedgerTemplatesForMonthQuery>
{
    public GetPendingLedgerTemplatesForMonthQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(1, 9998);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
    }
}