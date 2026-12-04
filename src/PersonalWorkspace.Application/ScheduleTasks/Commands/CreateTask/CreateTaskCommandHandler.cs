using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.CreateTask;

public sealed class CreateTaskCommandHandler : IRequestHandler<CreateTaskCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateTaskCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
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

        var task = new ScheduleTask
        {
            Title = request.Title.Trim(),
            Description = request.Description,
            Priority = request.Priority,
            EstimatedMinutes = request.EstimatedMinutes,
            DueDate = request.DueDate,
            Status = TaskStatus.Backlog,
            Tags = NormalizeTags(request.Tags),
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

    internal static string? NormalizeTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags))
        {
            return null;
        }

        var normalized = string.Join(',', tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return normalized.Length == 0 ? null : normalized;
    }
}
