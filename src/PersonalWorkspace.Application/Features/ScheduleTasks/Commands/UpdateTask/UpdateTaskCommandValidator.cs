// UpdateTaskCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;

public sealed class UpdateTaskCommandValidator : AbstractValidator<UpdateTaskCommand>
{
    public UpdateTaskCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Title).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Description)
            .MaximumLength(4000)
            .When(command => command.Description is not null);
        RuleFor(command => command.Priority).IsInEnum();
        RuleFor(command => command.EstimatedMinutes).InclusiveBetween(1, 24 * 60);
        RuleFor(command => command.Tags)
            .MaximumLength(500)
            .When(command => command.Tags is not null);
        RuleFor(command => command.RemindMinutesBefore)
            .InclusiveBetween(1, 7 * 24 * 60)
            .When(command => command.RemindMinutesBefore is not null);
        RuleFor(command => command)
            .Must(command => (command.ScheduledStart is null) == (command.ScheduledEnd is null))
            .WithMessage("Thời gian bắt đầu và kết thúc phải đi cùng nhau.");
        RuleFor(command => command.ScheduledEnd)
            .GreaterThan(command => command.ScheduledStart)
            .When(command => command.ScheduledStart is not null && command.ScheduledEnd is not null)
            .WithMessage("Giờ kết thúc phải sau giờ bắt đầu.");
    }
}