namespace PersonalWorkspace.Application.DTOs;

public sealed record LedgerLockStateDto(
    string? LockedMonth, 
    DateTime? LockedUntil);