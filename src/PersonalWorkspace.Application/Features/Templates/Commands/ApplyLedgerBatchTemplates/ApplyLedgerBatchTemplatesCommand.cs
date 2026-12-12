using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Templates.Commands.ApplyLedgerTemplate;

namespace PersonalWorkspace.Application.Templates.Commands.ApplyLedgerBatchTemplates;

public sealed record ApplyLedgerBatchTemplatesCommand(
    IReadOnlyList<Guid>? TemplateIds = null,
    int? Year = null,
    int? Month = null) : IRequest<int>;


public sealed class ApplyLedgerBatchTemplatesCommandHandler
    : IRequestHandler<ApplyLedgerBatchTemplatesCommand, int>
{
    private readonly IApplicationDbContext _context;
    private readonly IMediator _mediator;

    public ApplyLedgerBatchTemplatesCommandHandler(IApplicationDbContext context, IMediator mediator)
    {
        _context = context;
        _mediator = mediator;
    }

    public async Task<int> Handle(ApplyLedgerBatchTemplatesCommand request, CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> targetIds;

        if (request.TemplateIds is { Count: > 0 })
        {
            targetIds = request.TemplateIds.Distinct().ToList();
        }
        else
        {
            targetIds = await _context.LedgerTemplates
                .AsNoTracking()
                .OrderBy(t => t.DayOfMonth)
                .Select(t => t.Id)
                .ToListAsync(cancellationToken);
        }

        foreach (var id in targetIds)
        {
            await _mediator.Send(
                new ApplyTemplateCommand(id, request.Year, request.Month),
                cancellationToken);
        }

        return targetIds.Count;
    }
}