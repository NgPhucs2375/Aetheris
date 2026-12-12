using FluentValidation;

namespace PersonalWorkspace.Application.Settings;

public sealed class UpdateWorkHoursCommandValidator : AbstractValidator<UpdateWorkHoursCommand>
{
    public UpdateWorkHoursCommandValidator()
    {
        RuleFor(command => command.Periods)
            .NotEmpty()
            .Must(periods => periods.Count <= 6)
            .WithMessage("Tối đa 6 khung giờ làm việc.");

        RuleForEach(command => command.Periods).ChildRules(period =>
        {
            period.RuleFor(item => item.Start)
                .Must(value => TimeSpan.TryParse(value, out _))
                .WithMessage("Giờ bắt đầu không hợp lệ (HH:mm).");

            period.RuleFor(item => item.End)
                .Must(value => TimeSpan.TryParse(value, out _))
                .WithMessage("Giờ kết thúc không hợp lệ (HH:mm).");

            period.RuleFor(item => item)
                .Must(item => TimeSpan.TryParse(item.Start, out var start)
                              && TimeSpan.TryParse(item.End, out var end)
                              && start < end)
                .WithMessage("Giờ kết thúc phải sau giờ bắt đầu.");
        });
    }
}
