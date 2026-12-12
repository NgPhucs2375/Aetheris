// GetTransactionsQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Transactions.Queries.GetTransactions;

public sealed class GetTransactionsQueryValidator : AbstractValidator<GetTransactionsQuery>
{
    public GetTransactionsQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(1, 9998);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
        RuleFor(x => x.Type)
            .IsInEnum()
            .When(x => x.Type.HasValue);
        RuleFor(x => x.Search)
            .MaximumLength(200)
            .When(x => x.Search is not null);
    }
}