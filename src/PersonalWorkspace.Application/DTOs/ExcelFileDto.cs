namespace PersonalWorkspace.Application.DTOs;

public sealed record ExcelFileDto(
    string FileName, 
    string Base64);