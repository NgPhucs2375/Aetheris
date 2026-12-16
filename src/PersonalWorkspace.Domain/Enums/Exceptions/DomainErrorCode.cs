namespace PersonalWorkspace.Domain.Enums.Exceptions;

public enum DomainErrorCode
{
    // 1000 - 1999: Lỗi chung & Máy trạng thái (FSM)
    InvalidStateTransition = 1001, // Chuyển trạng thái sai quy tắc của máy trạng thái
    EntityNotFound = 1002,         // Không tìm thấy bản ghi theo Id trong SQLite
    ConcurrencyConflict = 1003,    // Xung đột cập nhật đồng thời
    DuplicateEntity = 1004,        // Trùng lặp dữ liệu duy nhất trong cùng phạm vi
    EntityInUse = 1005,            // Bản ghi đang được thực thể khác tham chiếu nên không thể xóa

    // 2000 - 2999: Phân hệ Tài chính (Finance)
    LedgerMonthLocked = 2001,      // Kỳ sổ cái của tháng đó đã bị khóa sổ
    WalletArchived = 2002,         // Ví đã bị lưu trữ/ngừng hoạt động
    InsufficientBalance = 2003,    // Số dư khả dụng của ví không đủ để thực hiện khoản chi hoặc chuyển tiền đi
    InvalidCurrencyConversion = 2004, // Lỗi quy đổi tiền tệ khi chuyển khoản giữa hai ví khác đơn vị tiền tệ
    TransactionTypeMismatch = 2005,// Chặn trường hợp tạo hoặc cập nhật Transaction gắn vào một Category khác loái
    SameWalletTransfer = 2006,     // Chặn việc chuyển tiền giữa hai tài khoản cùng một ví


    // 3000 - 3999: Phân hệ Kho tài liệu (Vault)
    VaultLocked = 3001,            // Kho tài liệu đang ở trạng thái khóa
    VaultIntegrityFailed = 3002,   // Kiểm tra toàn vẹn thất bại khi giải mã AES-256-GCM hoặc đối chiếu mã băm SHA-256
    ExecutableFileBlocked = 3003,  // Chặn đưa các định dạng file thực thi nguy hiểm
    FileSizeLimitExceeded = 3004,  // Chặn đưa file vượt quá giới hạn dung lượng cho phép
    VaultMasterPasswordNotSet = 3005, // Phân biệt rõ giữa "kho đang khóa (VaultLocked = 3001)" với "người dùng lần đầu mở kho chưa thiết lập mật khẩu chính",
    VaultFileMissing = 3006,       // Bản ghi metadata trong bảng VaultDocuments vẫn tồn tại (trạng thái Secured/Archived), nhưng tệp vật lý .vault trên ổ đĩa (VaultRootPath) bị mất hoặc bị xóa nhầm ngoài ứng dụng.
    DocumentPurged = 3007,          // Bản ghi metadata trong bảng VaultDocuments vẫn tồn tại (trạng thái Secured/Archived), nhưng tệp vật lý .vault trên ổ đĩa (VaultRootPath) đã bị xóa vĩnh viễn bằng thao tác "Purge" trong ứng dụng.
    VaultMasterPasswordAlreadySet = 3008, // Người dùng đã thiết lập mật khẩu chính cho kho tài liệu, không thể thiết lập lại mật khẩu chính lần nữa.


    // 4000 - 4999: Phân hệ Công việc & Xếp lịch (Schedule)
    InvalidScheduleRange = 4001,   // Khung thời gian xếp lịch không hợp lệ
    TaskAlreadyCompleted = 4002,   // Công việc đã hoàn thành (Completed), không cho phép sửa thời lượng ước tính, xếp lại lịch tự động hoặc thực hiện các thao tác chỉ dành cho task đang mở.



    // 5000 - 5999: Phân hệ Hệ thống & Sao lưu (System & Backup)
    InvalidBackupArchive = 5001,   // Tệp sao lưu không hợp lệ, không thể giải nén hoặc kiểm tra toàn vẹn thất bại
    FileStorageError = 5002,       // Lỗi lưu trữ tệp vật lý trên ổ đĩa, ví dụ: không đủ quyền truy cập, không đủ dung lượng, hoặc lỗi I/O
    InvalidLicenseKey = 5003       // Mã bản quyền (License Key) không hợp lệ, sai chữ ký hoặc đã hết hạn
}