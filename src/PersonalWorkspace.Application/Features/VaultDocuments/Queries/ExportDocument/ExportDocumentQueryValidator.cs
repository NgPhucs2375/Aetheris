using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.ExportDocument;

public sealed class ExportDocumentQueryValidator : AbstractValidator<ExportDocumentQuery>
{
    public ExportDocumentQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}