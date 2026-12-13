// UpdateVaultAutoLockCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateVaultAutoLock;

public sealed class UpdateVaultAutoLockCommandValidator : AbstractValidator<UpdateVaultAutoLockCommand>
{
    public UpdateVaultAutoLockCommandValidator()
    {
        RuleFor(x => x.Minutes)
            .InclusiveBetween(1, 120)
            .WithMessage("Thời gian tự khóa phải từ 1 đến 120 phút.");
    }
}