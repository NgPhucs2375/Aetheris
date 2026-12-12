using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.PreviewDocument;

public sealed class PreviewDocumentQueryValidator : AbstractValidator<PreviewDocumentQuery>
{
    public PreviewDocumentQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}