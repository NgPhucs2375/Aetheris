// GetUpcomingRecurringQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Transactions.Queries.GetUpcomingRecurring;

public sealed class GetUpcomingRecurringQueryValidator : AbstractValidator<GetUpcomingRecurringQuery>
{
    public GetUpcomingRecurringQueryValidator()
    {
        RuleFor(x => x.Days).InclusiveBetween(1, 365);
    }
}