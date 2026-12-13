namespace PersonalWorkspace.Application.DTOs;

public sealed record TaskTagStatDto(
    string Tag, 
    int TaskCount, 
    int ActiveCount);