using FluentValidation;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Goals.Commands.CreateGoal;

public sealed record CreateGoalCommand(
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    DateTime? Deadline) : IRequest<Guid>;

public sealed class CreateGoalCommandValidator : AbstractValidator<CreateGoalCommand>
{
    public CreateGoalCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.TargetAmount).GreaterThan(0);
        RuleFor(command => command.CurrentAmount).GreaterThanOrEqualTo(0);
        RuleFor(command => command)
            .Must(command => command.CurrentAmount <= command.TargetAmount)
            .WithMessage("Số tiền đã tiết kiệm không thể vượt mục tiêu.");
    }
}

public sealed class CreateGoalCommandHandler : IRequestHandler<CreateGoalCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateGoalCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = new Goal
        {
            Name = request.Name.Trim(),
            TargetAmount = request.TargetAmount,
            CurrentAmount = request.CurrentAmount,
            Deadline = request.Deadline
        };

        _context.Goals.Add(goal);
        await _context.SaveChangesAsync(cancellationToken);

        return goal.Id;
    }
}
