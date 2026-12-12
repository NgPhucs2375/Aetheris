// GetLedgerMonthlySummaryQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Ledger.Queries.GetLedgerMonthlySummary;

public sealed class GetLedgerMonthlySummaryQueryValidator : AbstractValidator<GetLedgerMonthlySummaryQuery>
{
    public GetLedgerMonthlySummaryQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(1, 9998);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
    }
}