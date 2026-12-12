namespace PersonalWorkspace.Application.DTOs;

public sealed record VaultFolderStatDto(string Folder, int DocumentCount);

public sealed record VaultSummaryDto(
    bool IsMasterPasswordConfigured,
    int TotalActiveDocuments,
    int SecuredCount,
    int ArchivedCount,
    int PurgedCount,
    long TotalOriginalSizeBytes,
    long TotalEncryptedSizeBytes,
    IReadOnlyList<VaultFolderStatDto> Folders);