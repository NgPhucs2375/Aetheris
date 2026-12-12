using System.Text.Json;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Settings;

public sealed class UpdateWorkHoursCommandHandler : IRequestHandler<UpdateWorkHoursCommand, Unit>
{
    private readonly IApplicationDbContext _context;

    public UpdateWorkHoursCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(UpdateWorkHoursCommand request, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(request.Periods);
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
