// GetTasksQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Queries.GetTasks;

public sealed record GetTasksQuery(
    TaskStatus? Status = null,
    TaskPriority? Priority = null,
    DateTime? From = null,
    DateTime? To = null,
    Guid? ParentId = null,
    string? Search = null) : IRequest<IReadOnlyList<TaskDto>>;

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
        var query = _context.ScheduleTasks
            .AsNoTracking()
            .Where(task => !task.IsDeleted);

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
                task.Status,
                task.Tags,
                task.ParentId,
                task.DocumentId,
                task.RemindMinutesBefore,
                task.Document != null ? task.Document.Title : null,
                task.Subtasks.Count(s => !s.IsDeleted),
                task.Subtasks.Count(s => !s.IsDeleted && s.Status == TaskStatus.Completed)))
            .ToListAsync(cancellationToken);
    }
}