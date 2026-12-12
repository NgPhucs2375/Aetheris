// ApplyScheduleCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Scheduling.Commands.ApplySchedule;

public sealed class ApplyScheduleCommandValidator : AbstractValidator<ApplyScheduleCommand>
{
    public ApplyScheduleCommandValidator()
    {
        RuleFor(x => x.Assignments).NotNull();
        RuleForEach(x => x.Assignments).ChildRules(assignment =>
        {
            assignment.RuleFor(a => a.TaskId).NotEmpty();
            assignment.RuleFor(a => a.ScheduledEndUtc)
                .GreaterThan(a => a.ScheduledStartUtc)
                .WithMessage("Thời điểm kết thúc lịch phải lớn hơn thời điểm bắt đầu.");
        });
    }
}