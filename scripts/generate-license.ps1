# Tạo mã bản quyền (License Key) offline cho khách hàng bằng Private Key nội bộ.
# Yêu cầu: Node.js và tệp secrets/license-private.pem (KHÔNG commit thư mục secrets/).
# Ví dụ:
#   powershell -ExecutionPolicy Bypass -File scripts/generate-license.ps1 -Email "khach@gmail.com"
#   powershell -ExecutionPolicy Bypass -File scripts/generate-license.ps1 -Email "khach@gmail.com" -Days 365

param(
    [Parameter(Mandatory = $true)]
    [string]$Email,
    [string]$Tier = "Pro",
    [int]$Days = 0
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$keyPath = Join-Path $root "secrets/license-private.pem"

if (-not (Test-Path $keyPath)) {
    throw "Không tìm thấy khóa bí mật tại '$keyPath'."
}

$expiresArg = if ($Days -gt 0) {
    (Get-Date).ToUniversalTime().AddDays($Days).ToString("o")
} else {
    ""
}

$js = @'
const crypto = require('crypto');
const fs = require('fs');

const [keyPath, email, tier, expiresAt] = process.argv.slice(1);
const privateKey = fs.readFileSync(keyPath, 'utf8');
const payload = {
  email,
  tier,
  issuedAtUtc: new Date().toISOString(),
  expiresAtUtc: expiresAt || null,
};
const payloadBytes = Buffer.from(JSON.stringify(payload), 'utf8');
const signature = crypto.sign('sha256', payloadBytes, {
  key: privateKey,
  dsaEncoding: 'ieee-p1363',
});
const toBase64Url = (buf) =>
  buf.toString('base64').replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '');

console.log(`AETH-${toBase64Url(payloadBytes)}.${toBase64Url(signature)}`);
'@

node -e $js $keyPath $Email $Tier $expiresArg
