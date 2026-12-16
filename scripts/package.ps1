# Package Aetheris as a portable build for end users (no .NET/Rust/Node needed).
# Usage: powershell -ExecutionPolicy Bypass -File scripts/package.ps1 [-Version 1.2.0]
param(
    [string]$Version = "1.2.0"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    Write-Host "==> 1/4 Build native core (Rust)" -ForegroundColor Cyan
    cargo build --release --manifest-path core-rust/Cargo.toml
    if ($LASTEXITCODE -ne 0) { throw "cargo build failed" }

    Write-Host "==> 2/4 Build UI (Vite single-file)" -ForegroundColor Cyan
    npm --prefix ui-refine ci --no-audit --no-fund
    if ($LASTEXITCODE -ne 0) { throw "npm ci failed" }
    npm --prefix ui-refine run build
    if ($LASTEXITCODE -ne 0) { throw "npm build failed" }

    Write-Host "==> 3/4 Publish self-contained win-x64" -ForegroundColor Cyan
    $outDir = Join-Path $root "release/Aetheris-$Version-win-x64"
    if (Test-Path $outDir) { Remove-Item -Recurse -Force $outDir }
    dotnet publish src/PersonalWorkspace.Desktop -c Release -r win-x64 --self-contained true /p:Version=$Version -o $outDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

    if (-not (Test-Path (Join-Path $outDir "personal_core.dll"))) {
        throw "personal_core.dll missing from publish output - check cargo build."
    }
    if (-not (Test-Path (Join-Path $outDir "ui/index.html"))) {
        throw "ui/index.html missing from publish output - check npm build."
    }

    Write-Host "==> 4/4 Create ZIP" -ForegroundColor Cyan
    $zip = Join-Path $root "release/Aetheris-$Version-win-x64.zip"
    if (Test-Path $zip) { Remove-Item -Force $zip }
    Compress-Archive -Path (Join-Path $outDir "*") -DestinationPath $zip -Force

    $sizeMb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
    Write-Host "Done: $zip ($sizeMb MB)" -ForegroundColor Green
    Write-Host "End users: unzip and run PersonalWorkspace.Desktop.exe" -ForegroundColor Green
}
finally {
    Pop-Location
}
