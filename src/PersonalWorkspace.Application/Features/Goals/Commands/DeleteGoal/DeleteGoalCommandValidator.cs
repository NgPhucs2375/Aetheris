// DeleteGoalCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Goals.Commands.DeleteGoal;

public sealed class DeleteGoalCommandValidator : AbstractValidator<DeleteGoalCommand>
{
    public DeleteGoalCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}