// CreateTaskCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;

public sealed record CreateTaskCommand(
    string Title,
    string? Description,
    TaskPriority Priority,
    int EstimatedMinutes,
    DateTime? DueDate,
    string? Tags = null,
    Guid? ParentId = null,
    Guid? DocumentId = null,
    int? RemindMinutesBefore = null,
    DateTime? ScheduledStart = null,
    DateTime? ScheduledEnd = null) : IRequest<Guid>;

public sealed class CreateTaskCommandHandler : IRequestHandler<CreateTaskCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        if (request.ParentId.HasValue)
        {
            var parent = await _context.ScheduleTasks.FindAsync([request.ParentId.Value], cancellationToken);
            if (parent is null || parent.IsDeleted)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.EntityNotFound,
                    "Công việc cha không tồn tại.");
            }

            if (parent.Status is TaskStatus.Completed or TaskStatus.Cancelled)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.TaskAlreadyCompleted,
                    "Không thể thêm công việc con vào công việc cha đã kết thúc.");
            }
        }

        if (request.DocumentId.HasValue)
        {
            var document = await _context.VaultDocuments.FindAsync([request.DocumentId.Value], cancellationToken)
                           ?? throw new BusinessRuleException(
                               DomainErrorCode.EntityNotFound,
                               "Tài liệu đính kèm không tồn tại.");

            if (document.Status == DocumentStatus.Purged)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.DocumentPurged,
                    "Không thể đính kèm tài liệu đã bị tiêu hủy.");
            }
        }

        var machine = new TaskStateMachine(TaskStatus.Backlog);

        if (request.ScheduledStart.HasValue && request.ScheduledEnd.HasValue)
        {
            if (request.ScheduledEnd <= request.ScheduledStart)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.InvalidScheduleRange,
                    "Giờ kết thúc phải sau giờ bắt đầu.");
            }

            var conflicting = await _context.ScheduleTasks
                .AsNoTracking()
                .Where(candidate => !candidate.IsDeleted
                                    && candidate.ScheduledStart < request.ScheduledEnd
                                    && candidate.ScheduledEnd > request.ScheduledStart
                                    && candidate.Status != TaskStatus.Completed
                                    && candidate.Status != TaskStatus.Cancelled)
                .Select(candidate => candidate.Title)
                .FirstOrDefaultAsync(cancellationToken);

            if (conflicting is not null)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.InvalidScheduleRange,
                    $"Trùng lịch với công việc \"{conflicting}\".");
            }

            machine.Schedule();
        }

        var task = new ScheduleTask
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Priority = request.Priority,
            EstimatedMinutes = request.EstimatedMinutes,
            DueDate = request.DueDate,
            Status = machine.State,
            Tags = TaskTagNormalizerHepler.Normalize(request.Tags),
            ParentId = request.ParentId,
            DocumentId = request.DocumentId,
            RemindMinutesBefore = request.RemindMinutesBefore,
            ScheduledStart = request.ScheduledStart,
            ScheduledEnd = request.ScheduledEnd
        };

        _context.ScheduleTasks.Add(task);
        await _context.SaveChangesAsync(cancellationToken);

        return task.Id;
    }
}