namespace PersonalWorkspace.Application.Common.Models;
/// <summary>
/// Phục vụ bước kiểm định InspectArchive trước khi Restore
/// </summary>
/// <param name="SchemaVersion"></param>
/// <param name="CreatedAtUtc"></param>
/// <param name="WalletCount"></param>
/// <param name="TransactionCount"></param>
/// <param name="DocumentCount"></param>
/// <param name="TaskCount"></param>
/// <param name="TotalSizeBytes"></param>
public sealed record BackupManifestDto(
    string SchemaVersion,
    DateTime CreatedAtUtc,
    int WalletCount,
    int TransactionCount,
    int DocumentCount,
    int TaskCount,
    long TotalSizeBytes);