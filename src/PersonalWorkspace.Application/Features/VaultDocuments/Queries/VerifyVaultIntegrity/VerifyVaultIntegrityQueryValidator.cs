using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.VerifyVaultIntegrity;

public sealed class VerifyVaultIntegrityQueryValidator : AbstractValidator<VerifyVaultIntegrityQuery>
{
    public VerifyVaultIntegrityQueryValidator()
    {
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}
