// CreateGoalCommand.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Goals.Commands.CreateGoal;

public sealed record CreateGoalCommand(
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    DateTime? Deadline) : IRequest<Guid>;

public sealed class CreateGoalCommandHandler : IRequestHandler<CreateGoalCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateGoalCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateGoalCommand request, CancellationToken cancellationToken)
    {
        var normalizedName = request.Name.Trim();
        var existingNames = await _context.Goals
            .AsNoTracking()
            .Select(g => g.Name)
            .ToListAsync(cancellationToken);

        if (existingNames.Any(n => string.Equals(n, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new BusinessRuleException(
                DomainErrorCode.DuplicateEntity,
                $"Mục tiêu '{normalizedName}' đã tồn tại.");
        }

        var goal = new Goal
        {
            Name = normalizedName,
            TargetAmount = request.TargetAmount,
            CurrentAmount = request.CurrentAmount,
            Deadline = request.Deadline,
            CreatedAt = DateTime.UtcNow
        };

        _context.Goals.Add(goal);
        await _context.SaveChangesAsync(cancellationToken);

        return goal.Id;
    }
}