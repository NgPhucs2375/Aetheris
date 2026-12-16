using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed class PurgeDocumentCommandValidator : AbstractValidator<PurgeDocumentCommand>
{
    public PurgeDocumentCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty()
            .WithMessage("Mã tài liệu cần tiêu hủy không được để trống.");
    }
}
