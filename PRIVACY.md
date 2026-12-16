# Chính sách Quyền riêng tư — Aetheris

**Cập nhật lần cuối:** 2026

Aetheris được thiết kế theo triết lý **Local-First & Zero-Cloud**:

1. **Không thu thập dữ liệu cá nhân:** Ứng dụng không gửi dữ liệu tài chính, tài liệu, lịch trình hay thông tin sử dụng (telemetry/analytics) ra bất kỳ máy chủ nào.
2. **Không mở cổng mạng:** Giao tiếp giữa giao diện và lõi xử lý diễn ra hoàn toàn trong bộ nhớ thông qua WebView2 WebMessage IPC.
3. **Mã hóa tại chỗ:** Tài liệu trong Kho được nén Zstd và mã hóa bằng AES-256-GCM với khóa dẫn xuất Argon2id từ mật khẩu chính của bạn. Mật khẩu thô không bao giờ được lưu xuống đĩa.
4. **Nhật ký lỗi (Log cục bộ):** Khi xảy ra lỗi hệ thống, ứng dụng chỉ ghi thông tin kỹ thuật vào `%LOCALAPPDATA%\Aetheris\logs` trên máy của bạn để phục vụ chẩn đoán khi bạn chủ động gửi hỗ trợ.
5. **Sao lưu do bạn kiểm soát:** Bản sao lưu `.zip` được tạo và lưu ngay trên máy tính của bạn theo đường dẫn bạn chọn.
