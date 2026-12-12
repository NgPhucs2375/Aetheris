using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.SetupVaultMasterPassword;

public sealed class SetupVaultMasterPasswordCommandValidator : AbstractValidator<SetupVaultMasterPasswordCommand>
{
    public SetupVaultMasterPasswordCommandValidator()
    {
        RuleFor(command => command.Password)
            .NotEmpty()
            .MinimumLength(8)
            .WithMessage("Mật khẩu chính phải có ít nhất 8 ký tự.");
    }
}