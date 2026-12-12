using PersonalWorkspace.Domain.Enums;

    namespace PersonalWorkspace.Application.DTOs;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    TransactionType Type,
    decimal? MonthlyLimit,
    string? ColorHex);
