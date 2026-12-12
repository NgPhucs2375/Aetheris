using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.DTOs;

public sealed record PendingTemplateDto(
    Guid Id,
    string Name,
    TransactionType Type,
    Guid WalletId,
    string WalletName,
    Guid CategoryId,
    string CategoryName,
    string? CategoryColorHex,
    decimal Amount,
    string? Note,
    int DayOfMonth,
    DateTime ExpectedDate);