// DeleteLedgerTemplateCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Templates.Commands.DeleteLedgerTemplate;

public sealed class DeleteLedgerTemplateCommandValidator : AbstractValidator<DeleteLedgerTemplateCommand>
{
    public DeleteLedgerTemplateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}