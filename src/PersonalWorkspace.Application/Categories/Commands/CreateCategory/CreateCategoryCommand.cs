using MediatR;
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.Categories.Commands.CreateCategory;

public sealed record CreateCategoryCommand(
    string Name,
    TransactionType Type,
    decimal? MonthlyLimit,
    string? ColorHex) : IRequest<Guid>;
