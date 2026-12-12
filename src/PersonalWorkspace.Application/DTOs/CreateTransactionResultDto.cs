using PersonalWorkspace.Domain.Enums;

namespace PersonalWorkspace.Application.DTOs;

public sealed record CreateTransactionResultDto(
    Guid Id, 
    decimal WalletBalance, 
    BudgetState? BudgetStatus);
