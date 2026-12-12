// GetUpcomingRemindersQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetUpcomingReminders;

public sealed class GetUpcomingRemindersQueryValidator : AbstractValidator<GetUpcomingRemindersQuery>
{
    public GetUpcomingRemindersQueryValidator()
    {
        RuleFor(x => x.WindowMinutes).InclusiveBetween(1, 1440);
    }
}