// Goals/Queries/GetGoalsSummary/GetGoalsSummaryQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Goals.Queries.GetGoalsSummary;

public sealed record GetGoalsSummaryQuery : IRequest<GoalsSummaryDto>;

public sealed class GetGoalsSummaryQueryHandler
    : IRequestHandler<GetGoalsSummaryQuery, GoalsSummaryDto>
{
    private readonly IApplicationDbContext _context;

    public GetGoalsSummaryQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<GoalsSummaryDto> Handle(
        GetGoalsSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var goals = await _context.Goals
            .AsNoTracking()
            .Select(g => new { g.TargetAmount, g.CurrentAmount })
            .ToListAsync(cancellationToken);

        var totalGoals = goals.Count;
        var completedGoals = goals.Count(g => g.CurrentAmount >= g.TargetAmount);
        var activeGoals = totalGoals - completedGoals;

        var totalTarget = goals.Sum(g => g.TargetAmount);
        var totalSaved = goals.Sum(g => g.CurrentAmount);

        var overallProgress = totalTarget > 0m
            ? Math.Min(100m, Math.Round(totalSaved * 100m / totalTarget, 1))
            : 0m;

        return new GoalsSummaryDto(
            totalGoals,
            activeGoals,
            completedGoals,
            totalTarget,
            totalSaved,
            overallProgress);
    }
}