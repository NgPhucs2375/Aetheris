// ContributeGoalCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Goals.Commands.ContributeGoal;

public sealed class ContributeGoalCommandValidator : AbstractValidator<ContributeGoalCommand>
{
    public ContributeGoalCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Amount)
            .NotEqual(0)
            .WithMessage("Số tiền điều chỉnh phải khác 0.");
    }
}