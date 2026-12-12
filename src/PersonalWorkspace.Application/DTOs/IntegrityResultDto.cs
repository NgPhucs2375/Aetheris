
namespace PersonalWorkspace.Application.DTOs;

public sealed record IntegrityResultDto(
    Guid Id, 
    string Title, 
    bool Ok, 
    string? Message);

