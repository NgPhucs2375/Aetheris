// UpdateTaskCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;

public sealed record UpdateTaskCommand(
    Guid Id,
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
    DateTime? ScheduledEnd = null) : IRequest<Unit>;

public sealed class UpdateTaskCommandHandler : IRequestHandler<UpdateTaskCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.ScheduleTasks.FindAsync([request.Id], cancellationToken);
        if (task is null || task.IsDeleted)
        {
            throw new BusinessRuleException(
                DomainErrorCode.EntityNotFound,
                "Công việc không tồn tại.");
        }

        if (task.Status is TaskStatus.Completed or TaskStatus.Cancelled)
        {
            throw new BusinessRuleException(
                DomainErrorCode.TaskAlreadyCompleted,
                "Không thể sửa công việc đã hoàn thành hoặc đã hủy.");
        }

        if (request.ParentId.HasValue)
        {
            if (request.ParentId.Value == task.Id)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.InvalidStateTransition,
                    "Công việc không thể là cha của chính nó.");
            }

            var parent = await _context.ScheduleTasks.FindAsync([request.ParentId.Value], cancellationToken);
            if (parent is null || parent.IsDeleted)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.EntityNotFound,
                    "Công việc cha không tồn tại.");
            }

            // Chặn vòng lặp cha - con
            var ancestorId = parent.ParentId;
            var depth = 0;
            while (ancestorId.HasValue && depth++ < 50)
            {
                if (ancestorId.Value == task.Id)
                {
                    throw new BusinessRuleException(
                        DomainErrorCode.InvalidStateTransition,
                        "Không thể chọn công việc con làm công việc cha (tạo vòng lặp phân cấp).");
                }

                ancestorId = await _context.ScheduleTasks
                    .AsNoTracking()
                    .Where(t => t.Id == ancestorId.Value)
                    .Select(t => t.ParentId)
                    .FirstOrDefaultAsync(cancellationToken);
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
                                    && candidate.Id != task.Id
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
        }

        task.Title = request.Title.Trim();
        task.Description = request.Description?.Trim();
        task.Priority = request.Priority;
        task.EstimatedMinutes = request.EstimatedMinutes;
        task.DueDate = request.DueDate;
        task.Tags = TaskTagNormalizerHepler.Normalize(request.Tags);
        task.ParentId = request.ParentId;
        task.DocumentId = request.DocumentId;
        task.RemindMinutesBefore = request.RemindMinutesBefore;
        task.ScheduledStart = request.ScheduledStart;
        task.ScheduledEnd = request.ScheduledEnd;

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}