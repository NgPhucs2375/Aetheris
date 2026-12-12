// GetWalletOverviewQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Wallets.Queries.GetWalletOverview;

public sealed class GetWalletOverviewQueryValidator : AbstractValidator<GetWalletOverviewQuery>
{
    public GetWalletOverviewQueryValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(1, 9998)
            .WithMessage("Năm phải nằm trong khoảng từ 1 đến 9998.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .WithMessage("Tháng phải nằm trong khoảng từ 1 đến 12.");
    }
}