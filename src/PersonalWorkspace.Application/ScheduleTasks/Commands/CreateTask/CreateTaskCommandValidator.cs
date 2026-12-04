using FluentValidation;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;

public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(command => command.Title).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Description).MaximumLength(2000);
        RuleFor(command => command.Priority).IsInEnum();
        RuleFor(command => command.EstimatedMinutes).GreaterThan(0).LessThanOrEqualTo(24 * 60);
        RuleFor(command => command.Tags).MaximumLength(500);
        RuleFor(command => command.RemindMinutesBefore)
            .InclusiveBetween(1, 7 * 24 * 60)
            .When(command => command.RemindMinutesBefore is not null);
    }
}
