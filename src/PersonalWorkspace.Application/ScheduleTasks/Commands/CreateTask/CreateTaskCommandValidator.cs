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
        RuleFor(command => command.ScheduledEnd)
            .NotNull()
            .When(command => command.ScheduledStart is not null)
            .WithMessage("Chọn giờ kết thúc khi xếp lịch.");
        RuleFor(command => command.ScheduledEnd)
            .GreaterThan(command => command.ScheduledStart)
            .When(command => command.ScheduledStart is not null && command.ScheduledEnd is not null)
            .WithMessage("Giờ kết thúc phải sau giờ bắt đầu.");
    }
}
