using FluentValidation;

namespace PersonalWorkspace.Application.Dashboard.Queries.GetTodayFocus;

public sealed class GetTodayFocusQueryValidator : AbstractValidator<GetTodayFocusQuery>
{
    public GetTodayFocusQueryValidator()
    {
        RuleFor(x => x.RecurringHorizonDays).InclusiveBetween(1, 60);
        RuleFor(x => x.GoalDeadlineHorizonDays).InclusiveBetween(1, 90);
    }
}