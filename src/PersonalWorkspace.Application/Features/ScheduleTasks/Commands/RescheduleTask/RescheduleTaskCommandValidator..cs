using FluentValidation;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.RescheduleTask;

public sealed class RescheduleTaskCommandValidator : AbstractValidator<RescheduleTaskCommand>
{
    public RescheduleTaskCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.NewStart).NotEmpty();
        RuleFor(x => x.NewEnd)
            .GreaterThan(x => x.NewStart)
            .WithMessage("Giờ kết thúc phải sau giờ bắt đầu.");
    }
}