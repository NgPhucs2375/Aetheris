using FluentValidation;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetDailyTimeBlocking;

public sealed class GetDailyTimeBlockingQueryValidator : AbstractValidator<GetDailyTimeBlockingQuery>
{
    public GetDailyTimeBlockingQueryValidator()
    {
        RuleFor(x => x.Date).NotEmpty();
    }
}