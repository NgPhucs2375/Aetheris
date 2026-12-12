using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;
using PersonalWorkspace.Domain.Exceptions;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.UpdateTask;

public sealed class UpdateTaskCommandHandler : IRequestHandler<UpdateTaskCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.ScheduleTasks.FindAsync([request.Id], cancellationToken)
                   ?? throw new DomainException("Công việc không tồn tại.");

        if (task.Status is TaskStatus.Completed or TaskStatus.Cancelled)
        {
            throw new DomainException("Không thể sửa công việc đã kết thúc.");
        }

        if (request.ParentId == task.Id)
        {
            throw new DomainException("Công việc không thể là cha của chính nó.");
        }

        if (request.ParentId is not null
            && await _context.ScheduleTasks.FindAsync([request.ParentId.Value], cancellationToken) is null)
        {
            throw new DomainException("Công việc cha không tồn tại.");
        }

        if (request.DocumentId is not null
            && await _context.VaultDocuments.FindAsync([request.DocumentId.Value], cancellationToken) is null)
        {
            throw new DomainException("Tài liệu đính kèm không tồn tại.");
        }

        if (request.ScheduledStart is not null && request.ScheduledEnd is not null)
        {
            if (request.ScheduledEnd <= request.ScheduledStart)
            {
                throw new DomainException("Giờ kết thúc phải sau giờ bắt đầu.");
            }

            var conflicting = await _context.ScheduleTasks
                .AsNoTracking()
                .Where(candidate => candidate.Id != task.Id
                                    && candidate.ScheduledStart < request.ScheduledEnd
                                    && candidate.ScheduledEnd > request.ScheduledStart
                                    && candidate.Status != TaskStatus.Completed
                                    && candidate.Status != TaskStatus.Cancelled)
                .Select(candidate => candidate.Title)
                .FirstOrDefaultAsync(cancellationToken);

            if (conflicting is not null)
            {
                throw new DomainException($"Trùng lịch với công việc \"{conflicting}\".");
            }
        }

        task.Title = request.Title.Trim();
        task.Description = request.Description;
        task.Priority = request.Priority;
        task.EstimatedMinutes = request.EstimatedMinutes;
        task.DueDate = request.DueDate;
        task.Tags = CreateTaskCommandHandler.NormalizeTags(request.Tags);
        task.ParentId = request.ParentId;
        task.DocumentId = request.DocumentId;
        task.RemindMinutesBefore = request.RemindMinutesBefore;

        if (request.ScheduledStart is not null)
        {
            task.ScheduledStart = request.ScheduledStart;
            task.ScheduledEnd = request.ScheduledEnd;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

public sealed class DeleteTaskCommandHandler : IRequestHandler<DeleteTaskCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.ScheduleTasks.FindAsync([request.Id], cancellationToken)
                   ?? throw new DomainException("Công việc không tồn tại.");

        _context.ScheduleTasks.Remove(task);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
