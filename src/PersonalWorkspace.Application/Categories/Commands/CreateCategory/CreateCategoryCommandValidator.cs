using FluentValidation;

namespace PersonalWorkspace.Application.Categories.Commands.CreateCategory;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(command => command.Type)
            .IsInEnum();

        RuleFor(command => command.MonthlyLimit)
            .GreaterThanOrEqualTo(0)
            .When(command => command.MonthlyLimit.HasValue);

        RuleFor(command => command.ColorHex)
            .MaximumLength(9)
            .When(command => command.ColorHex is not null);
    }
}
