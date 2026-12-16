using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Common.Interfaces;

public interface ILicenseService
{
    Task<LicenseStatusDto> GetStatusAsync(CancellationToken cancellationToken);
    Task<LicenseStatusDto> ActivateAsync(string licenseKey, CancellationToken cancellationToken);
    Task<LicenseStatusDto> DeactivateAsync(CancellationToken cancellationToken);
}
