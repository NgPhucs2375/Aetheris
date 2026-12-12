namespace PersonalWorkspace.Application.DTOs;

public sealed record VaultSearchResultDto(
    Guid Id, 
    string Title, 
    string? Folder, 
    string? Tags, 
    int Status, 
    string? Snippet);
