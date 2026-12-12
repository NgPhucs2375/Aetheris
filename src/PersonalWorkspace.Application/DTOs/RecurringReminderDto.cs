// RecurringReminderDto.cs
using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.DTOs;

public sealed record RecurringReminderDto(
    Guid TransactionId,
    string CategoryName,
    string? CategoryColorHex,
    string WalletName,
    decimal Amount,
    TransactionType Type,
    DateTime DueDate,
    string? Note);