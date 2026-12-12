// DeleteTaskCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.DeleteTask;

public sealed record DeleteTaskCommand(Guid Id) : IRequest<Unit>;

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
                   ?? throw new BusinessRuleException(
                       DomainErrorCode.EntityNotFound,
                       "Công việc không tồn tại.");

        if (task.IsDeleted)
        {
            return Unit.Value;
        }

        var nowUtc = DateTime.UtcNow;
        task.IsDeleted = true;
        task.DeletedAt = nowUtc;

        // Xóa mềm dây chuyền các công việc con trực thuộc (nếu có)
        var children = await _context.ScheduleTasks
            .Where(t => !t.IsDeleted && t.ParentId == task.Id)
            .ToListAsync(cancellationToken);

        foreach (var child in children)
        {
            child.IsDeleted = true;
            child.DeletedAt = nowUtc;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}