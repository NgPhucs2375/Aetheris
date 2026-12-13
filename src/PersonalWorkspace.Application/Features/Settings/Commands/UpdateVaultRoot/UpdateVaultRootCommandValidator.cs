// UpdateVaultRootCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateVaultRoot;

public sealed class UpdateVaultRootCommandValidator : AbstractValidator<UpdateVaultRootCommand>
{
    public UpdateVaultRootCommandValidator()
    {
        RuleFor(x => x.Path)
            .NotEmpty()
            .WithMessage("Chọn thư mục lưu Kho tài liệu.")
            .MaximumLength(500);
    }
}