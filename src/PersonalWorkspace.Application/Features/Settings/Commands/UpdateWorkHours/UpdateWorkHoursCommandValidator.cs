// UpdateWorkHoursCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateWorkHours;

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

        RuleFor(command => command.Periods)
            .Must(NoOverlappingPeriods)
            .WithMessage("Các khung giờ làm việc không được chồng lấn lên nhau.");
    }

    private static bool NoOverlappingPeriods(IReadOnlyList<DTOs.WorkPeriodDto>? periods)
    {
        if (periods is null || periods.Count <= 1)
        {
            return true;
        }

        var parsed = new List<(TimeSpan Start, TimeSpan End)>(periods.Count);
        foreach (var p in periods)
        {
            if (!TimeSpan.TryParse(p.Start, out var s) || !TimeSpan.TryParse(p.End, out var e) || s >= e)
            {
                return true;
            }
            parsed.Add((s, e));
        }

        parsed.Sort((a, b) => a.Start.CompareTo(b.Start));
        for (var i = 1; i < parsed.Count; i++)
        {
            if (parsed[i].Start < parsed[i - 1].End)
            {
                return false;
            }
        }

        return true;
    }
}