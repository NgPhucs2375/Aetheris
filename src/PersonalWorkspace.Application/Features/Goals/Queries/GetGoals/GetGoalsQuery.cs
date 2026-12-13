using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Goals.Queries.GetGoals;

public sealed record GetGoalsQuery(bool? OnlyCompleted = null) : IRequest<IReadOnlyList<GoalDto>>;

public sealed class GetGoalsQueryHandler : IRequestHandler<GetGoalsQuery, IReadOnlyList<GoalDto>>
{
    private readonly IApplicationDbContext _context;

    public GetGoalsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(GetGoalsQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Goals.AsNoTracking();

        if (request.OnlyCompleted.HasValue)
        {
            query = request.OnlyCompleted.Value
                ? query.Where(g => g.CurrentAmount >= g.TargetAmount)
                : query.Where(g => g.CurrentAmount < g.TargetAmount);
        }

        var goals = await query
            .OrderBy(g => g.CurrentAmount >= g.TargetAmount)
            .ThenBy(g => g.Deadline ?? DateTime.MaxValue)
            .ThenByDescending(g => g.CreatedAt)
            .ToListAsync(cancellationToken);

        return goals.Select(goal =>
        {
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
        }).ToList();
    }
}