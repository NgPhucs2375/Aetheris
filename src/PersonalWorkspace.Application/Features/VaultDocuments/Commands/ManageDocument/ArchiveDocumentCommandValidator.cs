using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed class ArchiveDocumentCommandValidator : AbstractValidator<ArchiveDocumentCommand>
{
    public ArchiveDocumentCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}