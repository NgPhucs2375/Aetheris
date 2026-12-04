using MediatR;

namespace PersonalWorkspace.Application.VaultDocuments.Queries.ExportDocument;

public sealed record ExportedDocumentDto(string FileName, string ContentBase64);

public sealed record ExportDocumentQuery(Guid Id, string Password) : IRequest<ExportedDocumentDto>;
