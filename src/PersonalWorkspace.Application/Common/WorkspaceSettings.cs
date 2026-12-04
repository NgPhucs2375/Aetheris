using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;

namespace PersonalWorkspace.Application.Common;

internal static class WorkspaceSettings
{
    public const string DefaultWorkHoursJson =
        """[{"start":"08:00","end":"11:30"},{"start":"13:30","end":"17:30"},{"start":"19:30","end":"22:00"}]""";

    public static async Task<string> GetOrCreateAsync(
        IApplicationDbContext context,
        string key,
        Func<string> valueFactory,
        CancellationToken cancellationToken)
    {
        var setting = await context.SystemSettings.FindAsync([key], cancellationToken);
        if (setting is not null)
        {
            return setting.Value;
        }

        var value = valueFactory();
        context.SystemSettings.Add(new SystemSetting { Key = key, Value = value });
        await context.SaveChangesAsync(cancellationToken);
        return value;
    }
}
