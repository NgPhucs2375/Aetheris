using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed class UpdateDocumentCommandValidator : AbstractValidator<UpdateDocumentCommand>
{
    public UpdateDocumentCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Title).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Tags).MaximumLength(500).When(command => command.Tags is not null);
    }
}
