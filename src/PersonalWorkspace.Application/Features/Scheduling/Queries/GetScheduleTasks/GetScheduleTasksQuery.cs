// GetScheduleTasksQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetScheduleTasks;

public sealed record GetScheduleTasksQuery(
    TaskStatus? Status = null,
    TaskPriority? Priority = null,
    DateTime? From = null,
    DateTime? To = null,
    Guid? ParentId = null,
    bool RootOnly = false,
    string? Search = null) : IRequest<IReadOnlyList<ScheduleTaskDto>>;

public sealed class GetScheduleTasksQueryHandler
    : IRequestHandler<GetScheduleTasksQuery, IReadOnlyList<ScheduleTaskDto>>
{
    private readonly IApplicationDbContext _context;

    public GetScheduleTasksQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ScheduleTaskDto>> Handle(
        GetScheduleTasksQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.ScheduleTasks
            .AsNoTracking()
            .Where(t => !t.IsDeleted);

        if (request.Status.HasValue)
        {
            query = query.Where(t => t.Status == request.Status.Value);
        }

        if (request.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == request.Priority.Value);
        }

        if (request.ParentId.HasValue)
        {
            query = query.Where(t => t.ParentId == request.ParentId.Value);
        }
        else if (request.RootOnly)
        {
            query = query.Where(t => t.ParentId == null);
        }

        if (request.From.HasValue)
        {
            query = query.Where(t =>
                (t.ScheduledStart != null && t.ScheduledStart >= request.From.Value) ||
                (t.DueDate != null && t.DueDate >= request.From.Value));
        }

        if (request.To.HasValue)
        {
            query = query.Where(t =>
                (t.ScheduledStart != null && t.ScheduledStart <= request.To.Value) ||
                (t.DueDate != null && t.DueDate <= request.To.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var escaped = request.Search.Trim()
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);
            var pattern = $"%{escaped}%";

            query = query.Where(t =>
                EF.Functions.Like(t.Title, pattern, "\\") ||
                (t.Description != null && EF.Functions.Like(t.Description, pattern, "\\")) ||
                (t.Tags != null && EF.Functions.Like(t.Tags, pattern, "\\")));
        }

        return await query
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.ScheduledStart ?? t.DueDate ?? DateTime.MaxValue)
            .Select(t => new ScheduleTaskDto(
                t.Id,
                t.Title,
                t.Description,
                t.Priority,
                t.EstimatedMinutes,
                t.ScheduledStart,
                t.ScheduledEnd,
                t.DueDate,
                t.Status,
                t.Tags,
                t.ParentId,
                t.Parent != null ? t.Parent.Title : null,
                t.DocumentId,
                t.Document != null ? t.Document.Title : null,
                t.RemindMinutesBefore,
                t.Subtasks.Count(s => !s.IsDeleted),
                t.Subtasks.Count(s => !s.IsDeleted && s.Status == TaskStatus.Completed)))
            .ToListAsync(cancellationToken);
    }
}