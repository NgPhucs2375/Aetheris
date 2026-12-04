using MediatR;

namespace PersonalWorkspace.Application.Categories.Commands.UpdateCategory;

public sealed record UpdateCategoryCommand(
    Guid Id,
    string Name,
    decimal? MonthlyLimit,
    string? ColorHex) : IRequest<Unit>;
