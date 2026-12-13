using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Queries.GetTaskTags;

public sealed record GetTaskTagsQuery : IRequest<IReadOnlyList<TaskTagStatDto>>;

public sealed class GetTaskTagsQueryHandler : IRequestHandler<GetTaskTagsQuery, IReadOnlyList<TaskTagStatDto>>
{
    private readonly IApplicationDbContext _context;

    public GetTaskTagsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TaskTagStatDto>> Handle(
        GetTaskTagsQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted && t.Tags != null && t.Tags != "")
            .Select(t => new { t.Tags, t.Status })
            .ToListAsync(cancellationToken);

        var stats = new Dictionary<string, (string DisplayName, int Total, int Active)>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            var isActive = row.Status is not (TaskStatus.Completed or TaskStatus.Cancelled);
            var tags = row.Tags!
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (var tag in tags)
            {
                if (stats.TryGetValue(tag, out var current))
                {
                    stats[tag] = (current.DisplayName, current.Total + 1, current.Active + (isActive ? 1 : 0));
                }
                else
                {
                    stats[tag] = (tag, 1, isActive ? 1 : 0);
                }
            }
        }

        return stats.Values
            .OrderByDescending(s => s.Active)
            .ThenByDescending(s => s.Total)
            .ThenBy(s => s.DisplayName)
            .Select(s => new TaskTagStatDto(s.DisplayName, s.Total, s.Active))
            .ToList();
    }
}