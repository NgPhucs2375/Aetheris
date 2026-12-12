using PersonalWorkspace.Domain.Enums;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Application.DTOs;

public sealed record LinkedTransactionDto(
    Guid Id,
    decimal Amount,
    TransactionType Type,
    DateTime TransactionDate,
    string? Note);

public sealed record LinkedTaskDto(
    Guid Id,
    string Title,
    TaskStatus Status,
    DateTime? DueDate);

public sealed record DocumentAssociationsDto(
    Guid DocumentId,
    string Title,
    IReadOnlyList<LinkedTransactionDto> Transactions,
    IReadOnlyList<LinkedTaskDto> Tasks);