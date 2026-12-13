// CreateGoalCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Goals.Commands.CreateGoal;

public sealed class CreateGoalCommandValidator : AbstractValidator<CreateGoalCommand>
{
    public CreateGoalCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.TargetAmount).GreaterThan(0);
        RuleFor(command => command.CurrentAmount).GreaterThanOrEqualTo(0);
        RuleFor(command => command)
            .Must(command => command.CurrentAmount <= command.TargetAmount)
            .WithMessage("Số tiền đã tiết kiệm không thể vượt quá số tiền mục tiêu.");
    }
}