using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ImportDocument;

public sealed class ImportDocumentCommandValidator : AbstractValidator<ImportDocumentCommand>
{
    public ImportDocumentCommandValidator()
    {
        RuleFor(command => command.FileName)
            .NotEmpty()
            .MaximumLength(260);

        RuleFor(command => command.ContentBase64)
            .NotEmpty();

        RuleFor(command => command.Password)
            .NotEmpty()
            .MinimumLength(8)
            .WithMessage("Mật khẩu chính phải có ít nhất 8 ký tự.");

        RuleFor(command => command.Title)
            .MaximumLength(200)
            .When(command => command.Title is not null);

        RuleFor(command => command.Tags)
            .MaximumLength(500)
            .When(command => command.Tags is not null);

        RuleFor(command => command.Folder)
            .MaximumLength(200)
            .When(command => command.Folder is not null);
    }
}