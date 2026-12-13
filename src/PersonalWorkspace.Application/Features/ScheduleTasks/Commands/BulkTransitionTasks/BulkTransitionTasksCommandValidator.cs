using FluentValidation;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.BulkTransitionTasks;

public sealed class BulkTransitionTasksCommandValidator : AbstractValidator<BulkTransitionTasksCommand>
{
    public BulkTransitionTasksCommandValidator()
    {
        RuleFor(x => x.TaskIds).NotEmpty();
        RuleForEach(x => x.TaskIds).NotEmpty();
        RuleFor(x => x.Action).NotEmpty().MaximumLength(50);
    }
}