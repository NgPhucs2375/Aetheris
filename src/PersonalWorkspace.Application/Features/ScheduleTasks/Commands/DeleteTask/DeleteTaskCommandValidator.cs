// DeleteTaskCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.DeleteTask;

public sealed class DeleteTaskCommandValidator : AbstractValidator<DeleteTaskCommand>
{
    public DeleteTaskCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}