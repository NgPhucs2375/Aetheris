using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.Goals.Queries.GetGoals;

public sealed record GoalDto(Guid Id, string Name, decimal TargetAmount, decimal CurrentAmount, DateTime? Deadline, DateTime CreatedAt);

public sealed record GetGoalsQuery : IRequest<IReadOnlyList<GoalDto>>;

public sealed class GetGoalsQueryHandler : IRequestHandler<GetGoalsQuery, IReadOnlyList<GoalDto>>
{
    private readonly IApplicationDbContext _context;

    public GetGoalsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(GetGoalsQuery request, CancellationToken cancellationToken)
    {
        return await _context.Goals
            .AsNoTracking()
            .OrderByDescending(goal => goal.CreatedAt)
            .Select(goal => new GoalDto(
                goal.Id,
                goal.Name,
                goal.TargetAmount,
                goal.CurrentAmount,
                goal.Deadline,
                goal.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
