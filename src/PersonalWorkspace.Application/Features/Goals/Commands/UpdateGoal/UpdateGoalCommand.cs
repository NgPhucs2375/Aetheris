using FluentValidation;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Goals.Commands.UpdateGoal;

public sealed record UpdateGoalCommand(
    Guid Id,
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    DateTime? Deadline) : IRequest<Unit>;

public sealed class UpdateGoalCommandValidator : AbstractValidator<UpdateGoalCommand>
{
    public UpdateGoalCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.TargetAmount).GreaterThan(0);
        RuleFor(command => command.CurrentAmount).GreaterThanOrEqualTo(0);
    }
}

public sealed record DeleteGoalCommand(Guid Id) : IRequest<Unit>;

public sealed class UpdateGoalCommandHandler : IRequestHandler<UpdateGoalCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateGoalCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = await _context.Goals.FindAsync([request.Id], cancellationToken)
                   ?? throw new DomainException("Mục tiêu không tồn tại.");

        if (request.TargetAmount <= 0 || request.CurrentAmount < 0 || request.CurrentAmount > request.TargetAmount)
        {
            throw new DomainException("Số tiền không hợp lệ.");
        }

        goal.Name = request.Name.Trim();
        goal.TargetAmount = request.TargetAmount;
        goal.CurrentAmount = request.CurrentAmount;
        goal.Deadline = request.Deadline;

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public sealed class DeleteGoalCommandHandler : IRequestHandler<DeleteGoalCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteGoalCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = await _context.Goals.FindAsync([request.Id], cancellationToken)
                   ?? throw new DomainException("Mục tiêu không tồn tại.");

        _context.Goals.Remove(goal);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
