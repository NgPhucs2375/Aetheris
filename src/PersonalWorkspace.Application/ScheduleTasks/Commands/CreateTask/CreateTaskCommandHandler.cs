using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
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
        var task = new ScheduleTask
        {
            Title = request.Title.Trim(),
            Description = request.Description,
            Priority = request.Priority,
            EstimatedMinutes = request.EstimatedMinutes,
            DueDate = request.DueDate,
            Status = TaskStatus.Backlog
        };

        _context.ScheduleTasks.Add(task);
        await _context.SaveChangesAsync(cancellationToken);

        return task.Id;
    }
}
