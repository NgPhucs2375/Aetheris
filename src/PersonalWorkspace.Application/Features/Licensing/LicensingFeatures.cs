using FluentValidation;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.DTOs;

namespace PersonalWorkspace.Application.Features.Licensing;

public sealed record GetLicenseStatusQuery : IRequest<LicenseStatusDto>;

public sealed class GetLicenseStatusQueryHandler : IRequestHandler<GetLicenseStatusQuery, LicenseStatusDto>
{
    private readonly ILicenseService _licenseService;

    public GetLicenseStatusQueryHandler(ILicenseService licenseService)
    {
        _licenseService = licenseService;
    }

    public Task<LicenseStatusDto> Handle(GetLicenseStatusQuery request, CancellationToken cancellationToken)
        => _licenseService.GetStatusAsync(cancellationToken);
}

public sealed record ActivateLicenseCommand(string LicenseKey) : IRequest<LicenseStatusDto>;

public sealed class ActivateLicenseCommandValidator : AbstractValidator<ActivateLicenseCommand>
{
    public ActivateLicenseCommandValidator()
    {
        RuleFor(command => command.LicenseKey)
            .NotEmpty()
            .WithMessage("Vui lòng nhập mã bản quyền (License Key).");
    }
}

public sealed class ActivateLicenseCommandHandler : IRequestHandler<ActivateLicenseCommand, LicenseStatusDto>
{
    private readonly ILicenseService _licenseService;

    public ActivateLicenseCommandHandler(ILicenseService licenseService)
    {
        _licenseService = licenseService;
    }

    public Task<LicenseStatusDto> Handle(ActivateLicenseCommand request, CancellationToken cancellationToken)
        => _licenseService.ActivateAsync(request.LicenseKey, cancellationToken);
}

public sealed record DeactivateLicenseCommand : IRequest<LicenseStatusDto>;

public sealed class DeactivateLicenseCommandHandler : IRequestHandler<DeactivateLicenseCommand, LicenseStatusDto>
{
    private readonly ILicenseService _licenseService;

    public DeactivateLicenseCommandHandler(ILicenseService licenseService)
    {
        _licenseService = licenseService;
    }

    public Task<LicenseStatusDto> Handle(DeactivateLicenseCommand request, CancellationToken cancellationToken)
        => _licenseService.DeactivateAsync(cancellationToken);
}
