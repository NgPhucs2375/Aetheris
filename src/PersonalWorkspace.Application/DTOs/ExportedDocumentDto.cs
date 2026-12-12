namespace PersonalWorkspace.Application.DTOs;

public sealed record ExportedDocumentDto(
    string FileName, 
    string ContentBase64);
