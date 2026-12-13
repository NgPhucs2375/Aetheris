// UpdateGoalCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Goals.Commands.UpdateGoal;

public sealed class UpdateGoalCommandValidator : AbstractValidator<UpdateGoalCommand>
{
    public UpdateGoalCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.TargetAmount).GreaterThan(0);
        RuleFor(command => command.CurrentAmount).GreaterThanOrEqualTo(0);
        RuleFor(command => command)
            .Must(command => command.CurrentAmount <= command.TargetAmount)
            .WithMessage("Số tiền đã tiết kiệm không thể vượt quá số tiền mục tiêu.");
    }
}