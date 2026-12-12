namespace PersonalWorkspace.Application.DTOs;

public sealed record WalletDto(
    Guid Id, 
    string Name, 
    decimal Balance, 
    string Currency, 
    bool IsArchived);
