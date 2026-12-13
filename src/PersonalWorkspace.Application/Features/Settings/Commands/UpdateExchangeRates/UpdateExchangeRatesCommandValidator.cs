// UpdateExchangeRatesCommandValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Settings.Commands.UpdateExchangeRates;

public sealed class UpdateExchangeRatesCommandValidator : AbstractValidator<UpdateExchangeRatesCommand>
{
    public UpdateExchangeRatesCommandValidator()
    {
        RuleFor(x => x.Rates).NotNull();
        RuleForEach(x => x.Rates).ChildRules(rate =>
        {
            rate.RuleFor(r => r.Currency)
                .NotEmpty()
                .Length(3)
                .Matches("^[A-Za-z]{3}$")
                .WithMessage("Mã tiền tệ phải gồm 3 ký tự chữ cái (VD: USD, EUR, JPY).");

            rate.RuleFor(r => r.RateToVnd)
                .GreaterThan(0)
                .WithMessage("Tỷ giá quy đổi sang VND phải lớn hơn 0.");
        });
    }
}