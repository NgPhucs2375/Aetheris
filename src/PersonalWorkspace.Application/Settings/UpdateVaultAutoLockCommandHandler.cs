using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Settings;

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
        if (request.Minutes is < 1 or > 120)
        {
            throw new DomainException("Thời gian tự khóa phải từ 1 đến 120 phút.");
        }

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
