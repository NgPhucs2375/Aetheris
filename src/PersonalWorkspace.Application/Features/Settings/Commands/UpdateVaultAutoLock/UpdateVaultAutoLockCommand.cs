// UpdateVaultAutoLockCommand.cs
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateVaultAutoLock;

public sealed record UpdateVaultAutoLockCommand(int Minutes) : IRequest<Unit>;

public sealed class UpdateVaultAutoLockCommandHandler
    : IRequestHandler<UpdateVaultAutoLockCommand, Unit>
{
    private const string Key = "VaultAutoLockMinutes";

    private readonly IApplicationDbContext _context;

    public UpdateVaultAutoLockCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(
        UpdateVaultAutoLockCommand request,
        CancellationToken cancellationToken)
    {
        var setting = await _context.SystemSettings.FindAsync([Key], cancellationToken);
        if (setting is null)
        {
            _context.SystemSettings.Add(new SystemSetting
            {
                Key = Key,
                Value = request.Minutes.ToString()
            });
        }
        else
        {
            setting.Value = request.Minutes.ToString();
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}