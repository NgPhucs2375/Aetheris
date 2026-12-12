using PersonalWorkspace.Domain.Common;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Domain.Entities;
// Tài liệu lưu trữ
public class VaultDocument : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string VaultFilePath { get; set; } = string.Empty;
    public long OriginalSizeBytes { get; set; }
    public long EncryptedSizeBytes { get; set; }
    public string ChecksumSha256 { get; set; } = string.Empty;
    public string? Tags { get; set; }
    public string? Folder { get; set; }
    public string? ContentType { get; set; }
    public string? ExtractedText { get; set; }
    public int Version { get; set; } = 1;
    public DateTime? PurgedAt { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
