// UpdateWorkHoursCommand.cs
using System.Text.Json;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateWorkHours;

public sealed record UpdateWorkHoursCommand(IReadOnlyList<WorkPeriodDto> Periods) : IRequest<Unit>;

public sealed class UpdateWorkHoursCommandHandler : IRequestHandler<UpdateWorkHoursCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateWorkHoursCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateWorkHoursCommand request, CancellationToken cancellationToken)
    {
        var sorted = request.Periods
            .Select(p => (Start: TimeSpan.Parse(p.Start), End: TimeSpan.Parse(p.End)))
            .OrderBy(p => p.Start)
            .Select(p => new WorkPeriodDto(p.Start.ToString(@"hh\:mm"), p.End.ToString(@"hh\:mm")))
            .ToList();

        var json = JsonSerializer.Serialize(sorted);
        var setting = await _context.SystemSettings.FindAsync(["WorkHoursJson"], cancellationToken);

        if (setting is null)
        {
            _context.SystemSettings.Add(new SystemSetting { Key = "WorkHoursJson", Value = json });
        }
        else
        {
            setting.Value = json;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}