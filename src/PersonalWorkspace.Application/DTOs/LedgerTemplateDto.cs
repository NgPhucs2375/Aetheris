// LedgerTemplateDto.cs
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.DTOs;

public sealed record LedgerTemplateDto(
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
    int DayOfMonth);