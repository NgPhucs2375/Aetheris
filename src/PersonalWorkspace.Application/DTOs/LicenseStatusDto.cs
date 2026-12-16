namespace PersonalWorkspace.Application.DTOs;

public sealed record LicenseStatusDto(
    bool IsLicensed,
    bool IsTrialActive,
    int TrialDaysRemaining,
    string? LicenseeEmail,
    string Tier,
    DateTime? ExpiresAtUtc,
    string StatusLabel);
