using FluentValidation;
using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;

public sealed record UpdateTaskCommand(
    Guid Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    int EstimatedMinutes,
    DateTime? DueDate,
    string? Tags = null,
    Guid? ParentId = null,
    Guid? DocumentId = null,
    int? RemindMinutesBefore = null,
    DateTime? ScheduledStart = null,
    DateTime? ScheduledEnd = null) : IRequest<Unit>;

public sealed class UpdateTaskCommandValidator : AbstractValidator<UpdateTaskCommand>
{
    public UpdateTaskCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Title).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Description).MaximumLength(4000);
        RuleFor(command => command.Priority).IsInEnum();
        RuleFor(command => command.EstimatedMinutes).InclusiveBetween(1, 24 * 60);
        RuleFor(command => command)
            .Must(command => (command.ScheduledStart is null) == (command.ScheduledEnd is null))
            .WithMessage("Thời gian bắt đầu và kết thúc phải đi cùng nhau.");
    }
}

public sealed record DeleteTaskCommand(Guid Id) : IRequest<Unit>;
