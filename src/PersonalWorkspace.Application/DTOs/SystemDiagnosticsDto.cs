namespace PersonalWorkspace.Application.DTOs;

public sealed record SystemDiagnosticsDto(
    string VaultRootPath,
    bool VaultDirectoryExists,
    long AvailableDiskFreeBytes,
    int ActiveDocumentsInDb,
    int PhysicalVaultFilesOnDisk,
    int MissingPhysicalFilesCount,
    int OrphanPhysicalFilesCount,
    string? LedgerLockedMonth);