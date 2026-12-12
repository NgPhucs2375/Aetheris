using MediatR;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ManageDocument;

public sealed record UpdateDocumentCommand(Guid Id, string Title, string? Tags, string? Folder = null) : IRequest<Unit>;

public sealed record ArchiveDocumentCommand(Guid Id) : IRequest<Unit>;

public sealed record PurgeDocumentCommand(Guid Id) : IRequest<Unit>;
