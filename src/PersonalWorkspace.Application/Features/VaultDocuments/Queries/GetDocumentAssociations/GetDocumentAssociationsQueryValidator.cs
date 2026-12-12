using FluentValidation;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.GetDocumentAssociations;

public sealed class GetDocumentAssociationsQueryValidator : AbstractValidator<GetDocumentAssociationsQuery>
{
    public GetDocumentAssociationsQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}