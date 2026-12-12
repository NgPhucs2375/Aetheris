// GetTaskDetailQuery.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetTaskDetail;

public sealed record TaskDetailDto(
    ScheduleTaskDto Task,
    IReadOnlyList<ScheduleTaskDto> Subtasks);

public sealed record GetTaskDetailQuery(Guid Id) : IRequest<TaskDetailDto>;

public sealed class GetTaskDetailQueryHandler : IRequestHandler<GetTaskDetailQuery, TaskDetailDto>
{
    private readonly IApplicationDbContext _context;

    public GetTaskDetailQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TaskDetailDto> Handle(GetTaskDetailQuery request, CancellationToken cancellationToken)
    {
        var task = await _context.ScheduleTasks
                       .AsNoTracking()
                       .Where(t => !t.IsDeleted && t.Id == request.Id)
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
                       .FirstOrDefaultAsync(cancellationToken)
                   ?? throw new BusinessRuleException(
                       DomainErrorCode.EntityNotFound,
                       "Công việc không tồn tại.");

        var subtasks = await _context.ScheduleTasks
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.ParentId == request.Id)
            .OrderByDescending(s => s.Priority)
            .ThenBy(s => s.DueDate ?? DateTime.MaxValue)
            .Select(s => new ScheduleTaskDto(
                s.Id,
                s.Title,
                s.Description,
                s.Priority,
                s.EstimatedMinutes,
                s.ScheduledStart,
                s.ScheduledEnd,
                s.DueDate,
                s.Status,
                s.Tags,
                s.ParentId,
                task.Title,
                s.DocumentId,
                s.Document != null ? s.Document.Title : null,
                s.RemindMinutesBefore,
                0,
                0))
            .ToListAsync(cancellationToken);

        return new TaskDetailDto(task, subtasks);
    }
}