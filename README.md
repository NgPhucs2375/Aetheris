# Personal Workspace

Local-first Windows desktop app hợp nhất quản lý tài chính, kho tài liệu mã hóa và xếp lịch công việc.

- **Host:** Photino.NET (.NET 10) — WebView2, zero-port IPC qua WebMessage.
- **Core nghiệp vụ:** C# Clean Architecture + MediatR + Stateless FSM + EF Core SQLite.
- **Native core:** Rust `personal_core.dll` — zstd + AES-256-GCM + Argon2id, scheduler greedy + backtracking.
- **UI:** Refine + Ant Design v5 + TypeScript (Vite).

Đặc tả: [spec.md](spec.md). Kế hoạch scaffold: [docs/superpowers/plans/](docs/superpowers/plans/).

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
cargo test --manifest-path core-rust/Cargo.toml
dotnet test
```
