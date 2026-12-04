using MediatR;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ImportDocument;

public sealed record ImportDocumentCommand(
    string FileName,
    string ContentBase64,
    string Password,
    string? Title,
    string? Tags,
    string? Folder = null,
    string? ContentType = null,
    string? ExtractedText = null) : IRequest<Guid>;
