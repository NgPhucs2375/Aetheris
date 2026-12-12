// GetScheduleTasksQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetScheduleTasks;

public sealed class GetScheduleTasksQueryValidator : AbstractValidator<GetScheduleTasksQuery>
{
    public GetScheduleTasksQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.Priority).IsInEnum().When(x => x.Priority.HasValue);
        RuleFor(x => x.Search).MaximumLength(200).When(x => x.Search is not null);
        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue);
    }
}