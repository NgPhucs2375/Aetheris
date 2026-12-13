// ContributeGoalCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Goals.Commands.ContributeGoal;

public sealed record ContributeGoalCommand(Guid Id, decimal Amount) : IRequest<GoalDto>;

public sealed class ContributeGoalCommandHandler : IRequestHandler<ContributeGoalCommand, GoalDto>
{
    private readonly IApplicationDbContext _context;

    public ContributeGoalCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<GoalDto> Handle(ContributeGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = await _context.Goals.FindAsync([request.Id], cancellationToken)
                   ?? throw new BusinessRuleException(
                       DomainErrorCode.EntityNotFound,
                       "Mục tiêu không tồn tại.");

        var nextAmount = goal.CurrentAmount + request.Amount;

        if (nextAmount < 0m)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InsufficientBalance,
                $"Số tiền rút vượt quá số tiền hiện có trong mục tiêu ({goal.CurrentAmount:N0}).");
        }

        if (nextAmount > goal.TargetAmount)
        {
            nextAmount = goal.TargetAmount;
        }

        goal.CurrentAmount = nextAmount;
        await _context.SaveChangesAsync(cancellationToken);

        var remaining = Math.Max(0m, goal.TargetAmount - goal.CurrentAmount);
        var progress = goal.TargetAmount > 0m
            ? Math.Min(100m, Math.Round(goal.CurrentAmount * 100m / goal.TargetAmount, 1))
            : 0m;

        return new GoalDto(
            goal.Id,
            goal.Name,
            goal.TargetAmount,
            goal.CurrentAmount,
            remaining,
            progress,
            goal.CurrentAmount >= goal.TargetAmount,
            goal.Deadline,
            goal.CreatedAt);
    }
}