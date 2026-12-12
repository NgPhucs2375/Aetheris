using PersonalWorkspace.Domain.Enums.Exceptions;

namespace PersonalWorkspace.Domain.Exceptions;

public sealed class VaultSecurityException : DomainException
{
    public Guid? DocumentId { get; }

    public VaultSecurityException(DomainErrorCode errorCode, string message, Guid? documentId = null)
        : base(errorCode, message)
    {
        DocumentId = documentId;
    }
}