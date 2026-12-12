// TransitionTaskCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;

public sealed class TransitionTaskCommandValidator : AbstractValidator<TransitionTaskCommand>
{
    public TransitionTaskCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Action).NotEmpty().MaximumLength(50);
        RuleFor(command => command)
            .Must(command => (command.ScheduledStart is null) == (command.ScheduledEnd is null))
            .WithMessage("Thời gian bắt đầu và kết thúc phải đi cùng nhau.");
        RuleFor(command => command.ScheduledEnd)
            .GreaterThan(command => command.ScheduledStart)
            .When(command => command.ScheduledStart is not null && command.ScheduledEnd is not null)
            .WithMessage("Giờ kết thúc phải sau giờ bắt đầu.");
    }
}