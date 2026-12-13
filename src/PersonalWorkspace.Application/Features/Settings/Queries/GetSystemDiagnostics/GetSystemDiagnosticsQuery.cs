using MediatR;
using Microsoft.EntityFrameworkCore;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Settings.Queries.GetSystemDiagnostics;

public sealed record GetSystemDiagnosticsQuery : IRequest<SystemDiagnosticsDto>;

public sealed class GetSystemDiagnosticsQueryHandler
    : IRequestHandler<GetSystemDiagnosticsQuery, SystemDiagnosticsDto>
{
    private readonly IApplicationDbContext _context;

    public GetSystemDiagnosticsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SystemDiagnosticsDto> Handle(
        GetSystemDiagnosticsQuery request,
        CancellationToken cancellationToken)
    {
        var vaultRootSetting = await _context.SystemSettings.FindAsync(["VaultRootPath"], cancellationToken);
        var vaultRoot = vaultRootSetting?.Value is { Length: > 0 } configuredRoot
            ? configuredRoot
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "PersonalVault");

        var directoryExists = Directory.Exists(vaultRoot);

        long freeBytes = 0;
        try
        {
            var rootAnchor = Path.GetPathRoot(Path.GetFullPath(vaultRoot));
            if (!string.IsNullOrEmpty(rootAnchor))
            {
                freeBytes = new DriveInfo(rootAnchor).AvailableFreeSpace;
            }
        }
        catch (Exception)
        {
            freeBytes = 0;
        }

        var activeDocs = await _context.VaultDocuments
            .AsNoTracking()
            .Where(d => d.Status != DocumentStatus.Purged)
            .Select(d => d.VaultFilePath)
            .ToListAsync(cancellationToken);

        var expectedFileNames = activeDocs
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrEmpty(name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var physicalFileNames = directoryExists
            ? Directory.EnumerateFiles(vaultRoot, "*.vault")
                .Select(Path.GetFileName)
                .Where(name => !string.IsNullOrEmpty(name))
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string?>(StringComparer.OrdinalIgnoreCase);

        var missingCount = expectedFileNames.Count(name => !physicalFileNames.Contains(name));
        var orphanCount = physicalFileNames.Count(name => !expectedFileNames.Contains(name));

        var lockedUntil = await WorkspaceSettings.GetLedgerLockedUntilAsync(_context, cancellationToken);
        var lockedMonth = lockedUntil?.ToString("yyyy-MM");

        return new SystemDiagnosticsDto(
            vaultRoot,
            directoryExists,
            freeBytes,
            activeDocs.Count,
            physicalFileNames.Count,
            missingCount,
            orphanCount,
            lockedMonth);
    }
}