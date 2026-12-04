using FluentValidation;

namespace PersonalWorkspace.Application.Categories.Commands.UpdateCategory;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100);
        RuleFor(command => command.MonthlyLimit)
            .GreaterThanOrEqualTo(0)
            .When(command => command.MonthlyLimit.HasValue);
        RuleFor(command => command.ColorHex)
            .MaximumLength(9)
            .When(command => command.ColorHex is not null);
    }
}
