// DeleteGoalCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Goals.Commands.DeleteGoal;

public sealed record DeleteGoalCommand(Guid Id) : IRequest<Unit>;

public sealed class DeleteGoalCommandHandler : IRequestHandler<DeleteGoalCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public DeleteGoalCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(DeleteGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = await _context.Goals.FindAsync([request.Id], cancellationToken)
                   ?? throw new BusinessRuleException(
                       DomainErrorCode.EntityNotFound,
                       "Mục tiêu không tồn tại.");

        _context.Goals.Remove(goal);
        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}