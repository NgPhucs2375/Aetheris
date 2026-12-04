# Personal Workspace

Local-first Windows desktop app hợp nhất quản lý tài chính, kho tài liệu mã hóa và xếp lịch công việc. Không cloud, không tài khoản — dữ liệu nằm trên máy.

- **Host:** Photino.NET (.NET 10) — WebView2, zero-port IPC qua WebMessage.
- **Core nghiệp vụ:** C# Clean Architecture + MediatR CQRS + Stateless FSM + EF Core SQLite (WAL).
- **Native core:** Rust `personal_core.dll` — zstd + AES-256-GCM + Argon2id, scheduler greedy + backtracking.
- **UI:** Refine + Ant Design v5 + TypeScript (Vite), đóng gói single-file.

Native core: Rust (zstd + AES-256-GCM + Argon2id, scheduler greedy + backtracking). Đặc tả và kịch bản demo bảo vệ là tài liệu nội bộ — không kèm trong repo.

## Kiến trúc

```mermaid
flowchart LR
    subgraph UI["React 19 + Ant Design (ui-refine)"]
        Pages["Tài chính · Kho tài liệu · Công việc · Cài đặt"]
    end

    subgraph Host["Photino.NET (Desktop)"]
        Router["WebMessageRouter<br/>JSON envelope {requestId, action, payload}"]
        Reminder["ReminderService<br/>60s timer → notification.show"]
    end

    subgraph App["Application (MediatR CQRS)"]
        Handlers["Commands / Queries + Validators"]
    end

    subgraph Domain["Domain"]
        Entities["Entities + StateMachines + Enums"]
    end

    subgraph Infra["Infrastructure"]
        EF["EF Core → workspace.db (SQLite WAL)"]
        Crypto["IVaultCryptoService"]
        Sched["ISchedulerService"]
    end

    Rust["personal_core.dll (Rust FFI)<br/>zstd · AES-256-GCM · Argon2id · solver"]

    Pages -- "window.external.sendMessage" --> Router
    Router --> Handlers
    Handlers --> Entities
    Handlers --> EF
    Handlers --> Crypto & Sched
    Crypto & Sched --> Rust
    Reminder --> Pages
```

Luồng chính: UI gửi `{requestId, action, payload}` qua WebMessage → router phân giải action → MediatR handler → EF Core/FFI Rust → trả JSON `{requestId, success, data, errors}`. Không mở cổng TCP nào.

## Tính năng theo module

| Module | Điểm chính |
|---|---|
| **Tài chính** | Ví đa tiền tệ + tỷ giá, danh mục + hạn mức tháng, nhập nhanh kiểu bảng tính (Enter để lưu), mẫu thu chi áp dụng 1 nút, giao dịch định kỳ, chốt sổ tháng (khóa sửa; bổ sung bằng cờ "Bút toán điều chỉnh" để audit), báo cáo dòng tiền 30 ngày, xuất CSV/Excel |
| **Kho tài liệu** | Import nhiều file → nén zstd + mã hóa AES-256-GCM (Argon2id derive key, salt lưu, mật khẩu không lưu), kiểm tra toàn vẹn SHA-256, tìm kiếm toàn văn trên metadata/văn bản trích xuất, xem trước ảnh/PDF/text, mở bằng ứng dụng ngoài, cây thư mục, tự khóa sau X phút, chọn ổ lưu (máy nhiều ổ) |
| **Công việc** | Backlog + FSM trạng thái, lịch tháng, lưới tuần 6h–22h kéo-thả, xếp lịch tự động khi mở app (Rust solver + khung giờ làm việc), nhắc việc trước hạn/thông báo đẩy Windows |
| **Hệ thống** | Chuông thông báo có trạng thái đã đọc, command palette Ctrl+K, sao lưu ZIP toàn bộ (db + vault), responsive 1024px |

## Yêu cầu

- .NET SDK 10
- Rust toolchain (stable)
- Node.js 24+

## Build

```bash
# 1. Native core -> core-rust/target/release/personal_core.dll
cd core-rust && cargo build --release && cd ..

# 2. UI -> ui-refine/dist/index.html (single-file)
cd ui-refine && npm install && npm run build && cd ..

# 3. Host
dotnet build
dotnet run --project src/PersonalWorkspace.Desktop
```

## Test

```bash
cargo test --manifest-path core-rust/Cargo.toml   # solver + crypto
dotnet test                                        # 22 domain + 10 E2E
```

CI: [.github/workflows/ci.yml](.github/workflows/ci.yml) — Windows runner, chạy Rust + .NET + UI build trên mỗi push/PR.

## Cấu trúc

```
src/
  PersonalWorkspace.Domain/         # entity, FSM, enum, lỗi nghiệp vụ
  PersonalWorkspace.Application/    # MediatR commands/queries, validators
  PersonalWorkspace.Infrastructure/ # EF Core, crypto/scheduler FFI, backup
  PersonalWorkspace.Desktop/        # Photino host, WebMessageRouter, ReminderService
core-rust/                          # vault-crypto · auto-scheduler · ffi-bridge
ui-refine/                          # React + AntD (single-file build)
tests/
  PersonalWorkspace.Domain.Tests/   # 22 unit tests
  PersonalWorkspace.E2eTests/       # 10 kịch bản đầu-cuối qua router
```
