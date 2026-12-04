using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.GetVaultDocuments;

public sealed record VaultDocumentDto(
    Guid Id,
    string Title,
    string OriginalFileName,
    long OriginalSizeBytes,
    long EncryptedSizeBytes,
    string? Tags,
    DocumentStatus Status,
    DateTime CreatedAt,
    string? Folder,
    string? ContentType,
    int Version);
