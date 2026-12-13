// UpdateGoalCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Goals.Commands.UpdateGoal;

public sealed record UpdateGoalCommand(
    Guid Id,
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    DateTime? Deadline) : IRequest<Unit>;

public sealed class UpdateGoalCommandHandler : IRequestHandler<UpdateGoalCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateGoalCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = await _context.Goals.FindAsync([request.Id], cancellationToken)
                   ?? throw new BusinessRuleException(
                       DomainErrorCode.EntityNotFound,
                       "Mục tiêu không tồn tại.");

        var normalizedName = request.Name.Trim();
        var otherNames = await _context.Goals
            .AsNoTracking()
            .Where(g => g.Id != request.Id)
            .Select(g => g.Name)
            .ToListAsync(cancellationToken);

        if (otherNames.Any(n => string.Equals(n, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException(
                DomainErrorCode.DuplicateEntity,
                $"Mục tiêu '{normalizedName}' đã tồn tại.");
        }

        goal.Name = normalizedName;
        goal.TargetAmount = request.TargetAmount;
        goal.CurrentAmount = request.CurrentAmount;
        goal.Deadline = request.Deadline;

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}