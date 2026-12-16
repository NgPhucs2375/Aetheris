using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Infrastructure.Licensing;

public sealed class LicenseService : ILicenseService
{
    private const string LicenseKeySetting = "LicenseKey";
    private const string TrialStartedSetting = "TrialStartedAtUtc";
    private const int TrialDurationDays = 14;
    private const string KeyPrefix = "AETH-";

    // Khóa công khai ECDSA P-256 (SPKI DER Base64) dùng để xác minh chữ ký bản quyền offline.
    private const string PublicKeySpkiBase64 =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAElI3lXV1mytyr0wI0eGxU8gWTY16Nj7Ex6yLGKNXloxoAFD1Sqs0qSaFl5Vx9QNJaDxWDgDVsKLiBYc7RtpTSaQ==";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IApplicationDbContext _context;

    public LicenseService(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<LicenseStatusDto> GetStatusAsync(CancellationToken cancellationToken)
    {
        var trialStart = await EnsureTrialStartedAsync(cancellationToken);
        var savedKey = (await _context.SystemSettings.FindAsync([LicenseKeySetting], cancellationToken))?.Value;

        if (!string.IsNullOrWhiteSpace(savedKey) && TryParseAndVerify(savedKey, out var payload, out _))
        {
            var isExpired = payload.ExpiresAtUtc is { } exp && exp < DateTime.UtcNow;
            if (!isExpired)
            {
                return new LicenseStatusDto(
                    IsLicensed: true,
                    IsTrialActive: false,
                    TrialDaysRemaining: 0,
                    LicenseeEmail: payload.Email,
                    Tier: payload.Tier,
                    ExpiresAtUtc: payload.ExpiresAtUtc,
                    StatusLabel: $"Đã kích hoạt {payload.Tier} ({payload.Email})");
            }
        }

        return BuildTrialStatus(trialStart);
    }

    public async Task<LicenseStatusDto> ActivateAsync(string licenseKey, CancellationToken cancellationToken)
    {
        if (!TryParseAndVerify(licenseKey.Trim(), out var payload, out var error))
        {
            throw new BusinessRuleException(
                DomainErrorCode.InvalidLicenseKey,
                error ?? "Mã bản quyền (License Key) không hợp lệ hoặc đã bị chỉnh sửa.");
        }

        if (payload.ExpiresAtUtc is { } exp && exp < DateTime.UtcNow)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InvalidLicenseKey,
                $"Mã bản quyền đã hết hạn vào ngày {exp:dd/MM/yyyy}.");
        }

        var normalizedKey = licenseKey.Trim();
        var existing = await _context.SystemSettings.FindAsync([LicenseKeySetting], cancellationToken);
        if (existing is null)
        {
            _context.SystemSettings.Add(new SystemSetting
            {
                Key = LicenseKeySetting,
                Value = normalizedKey
            });
        }
        else
        {
            existing.Value = normalizedKey;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new LicenseStatusDto(
            IsLicensed: true,
            IsTrialActive: false,
            TrialDaysRemaining: 0,
            LicenseeEmail: payload.Email,
            Tier: payload.Tier,
            ExpiresAtUtc: payload.ExpiresAtUtc,
            StatusLabel: $"Đã kích hoạt {payload.Tier} ({payload.Email})");
    }

    public async Task<LicenseStatusDto> DeactivateAsync(CancellationToken cancellationToken)
    {
        var existing = await _context.SystemSettings.FindAsync([LicenseKeySetting], cancellationToken);
        if (existing is not null)
        {
            _context.SystemSettings.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var trialStart = await EnsureTrialStartedAsync(cancellationToken);
        return BuildTrialStatus(trialStart);
    }

    private async Task<DateTime> EnsureTrialStartedAsync(CancellationToken cancellationToken)
    {
        var existing = await _context.SystemSettings.FindAsync([TrialStartedSetting], cancellationToken);
        if (existing is null)
        {
            var now = DateTime.UtcNow;
            _context.SystemSettings.Add(new SystemSetting
            {
                Key = TrialStartedSetting,
                Value = now.ToString("O", CultureInfo.InvariantCulture)
            });
            await _context.SaveChangesAsync(cancellationToken);
            return now;
        }

        return DateTime.TryParse(
            existing.Value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed
            : DateTime.UtcNow;
    }

    private static LicenseStatusDto BuildTrialStatus(DateTime trialStartUtc)
    {
        var elapsedDays = (DateTime.UtcNow - trialStartUtc).TotalDays;
        var remaining = Math.Max(0, (int)Math.Ceiling(TrialDurationDays - elapsedDays));
        var isTrialActive = remaining > 0;
        var label = isTrialActive
            ? $"Dùng thử Pro (còn {remaining} ngày)"
            : "Hết hạn dùng thử — Chế độ miễn phí";

        return new LicenseStatusDto(
            IsLicensed: false,
            IsTrialActive: isTrialActive,
            TrialDaysRemaining: remaining,
            LicenseeEmail: null,
            Tier: isTrialActive ? "Trial" : "Free",
            ExpiresAtUtc: trialStartUtc.AddDays(TrialDurationDays),
            StatusLabel: label);
    }

    private static bool TryParseAndVerify(
        string licenseKey,
        out LicensePayload payload,
        out string? errorMessage)
    {
        payload = default!;
        errorMessage = null;

        if (!licenseKey.StartsWith(KeyPrefix, StringComparison.Ordinal))
        {
            errorMessage = "Định dạng License Key không hợp lệ (phải bắt đầu bằng AETH-).";
            return false;
        }

        var body = licenseKey[KeyPrefix.Length..];
        var parts = body.Split('.');
        if (parts.Length != 2)
        {
            errorMessage = "Định dạng License Key không hợp lệ.";
            return false;
        }

        byte[] payloadBytes;
        byte[] signatureBytes;
        try
        {
            payloadBytes = Base64UrlDecode(parts[0]);
            signatureBytes = Base64UrlDecode(parts[1]);
        }
        catch (FormatException)
        {
            errorMessage = "Không giải mã được nội dung License Key.";
            return false;
        }

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKeySpkiBase64), out _);
        if (!ecdsa.VerifyData(
                payloadBytes,
                signatureBytes,
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
        {
            errorMessage = "Chữ ký License Key không hợp lệ.";
            return false;
        }

        try
        {
            var decoded = JsonSerializer.Deserialize<LicensePayload>(
                Encoding.UTF8.GetString(payloadBytes),
                JsonOptions);
            if (decoded is null || string.IsNullOrWhiteSpace(decoded.Email) || string.IsNullOrWhiteSpace(decoded.Tier))
            {
                errorMessage = "Dữ liệu bên trong License Key bị thiếu thông tin.";
                return false;
            }

            payload = decoded;
            return true;
        }
        catch (JsonException)
        {
            errorMessage = "Dữ liệu bên trong License Key không đúng định dạng.";
            return false;
        }
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
        }

        return Convert.FromBase64String(padded);
    }

    private sealed record LicensePayload(
        string Email,
        string Tier,
        DateTime IssuedAtUtc,
        DateTime? ExpiresAtUtc);
}
