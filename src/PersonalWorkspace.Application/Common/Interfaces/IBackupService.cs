using PersonalWorkspace.Application.Common.Models;

namespace PersonalWorkspace.Application.Common.Interfaces;

public interface IBackupService
{
    string CreateSnapshot(string vaultRootPath); // Tạo 1 bản snapshot của đường dẫn vault, giữ nguyên như hiện tại, bổ sung nhúng thêm 1 file nhỏ manifest.json (ghi ngày tạo, phiên bản Schema DB, số lượng bản ghi)
    BackupManifestDto InspectArchive(string zipFilePath);   // Giải nén kiểm tra cấu trúc Zip, đọc manifest.json và return về bản tóm tắt để UI show
    Task RestoreSnapshotAsync(string zipFilePath, string vaultRootPath, CancellationToken ct); // Thực thi quy trình ngắt connect DB, hoán đổi thư mục với .bak dự phognf và đưa dữ liệu mới vào hoạt động

}
