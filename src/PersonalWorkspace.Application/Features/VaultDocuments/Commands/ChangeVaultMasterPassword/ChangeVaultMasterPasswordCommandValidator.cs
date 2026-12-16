using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ChangeVaultMasterPassword;

public sealed class ChangeVaultMasterPasswordCommandValidator : AbstractValidator<ChangeVaultMasterPasswordCommand>
{
    public ChangeVaultMasterPasswordCommandValidator()
    {
        RuleFor(command => command.CurrentPassword)
            .NotEmpty()
            .WithMessage("Vui lòng nhập mật khẩu chính hiện tại.");

        RuleFor(command => command.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .WithMessage("Mật khẩu chính mới phải có ít nhất 8 ký tự.");

        RuleFor(command => command)
            .Must(command => !string.Equals(command.CurrentPassword, command.NewPassword, StringComparison.Ordinal))
            .WithMessage("Mật khẩu mới phải khác mật khẩu hiện tại.");
    }
}
