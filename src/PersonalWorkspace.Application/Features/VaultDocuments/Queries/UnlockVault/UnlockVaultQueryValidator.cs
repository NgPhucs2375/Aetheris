using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.UnlockVault;

public sealed class UnlockVaultQueryValidator : AbstractValidator<UnlockVaultQuery>
{
    public UnlockVaultQueryValidator()
    {
        RuleFor(query => query.Password)
            .NotEmpty()
            .MinimumLength(8)
            .WithMessage("Mật khẩu chính phải có ít nhất 8 ký tự.");
    }
}