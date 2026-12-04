using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;

public sealed record GetTasksQuery : IRequest<IReadOnlyList<TaskDto>>;

public sealed class GetTasksQueryHandler : IRequestHandler<GetTasksQuery, IReadOnlyList<TaskDto>>
{
    private readonly IApplicationDbContext _context;

    public GetTasksQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TaskDto>> Handle(
        GetTasksQuery request,
        CancellationToken cancellationToken)
    {
        return await _context.ScheduleTasks
            .AsNoTracking()
            .OrderBy(task => task.ScheduledStart ?? DateTime.MaxValue)
            .ThenByDescending(task => task.Priority)
            .Select(task => new TaskDto(
                task.Id,
                task.Title,
                task.Description,
                task.Priority,
                task.EstimatedMinutes,
                task.ScheduledStart,
                task.ScheduledEnd,
                task.DueDate,
                task.Status))
            .ToListAsync(cancellationToken);
    }
}
