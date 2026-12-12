namespace PersonalWorkspace.Application.DTOs;

public sealed record PreviewDocumentDto(
    string ContentType, 
    string Base64, 
    string FileName);
