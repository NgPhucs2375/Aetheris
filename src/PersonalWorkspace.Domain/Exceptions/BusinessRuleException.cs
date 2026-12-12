using PersonalWorkspace.Domain.Enums.Exceptions;

namespace PersonalWorkspace.Domain.Exceptions;

public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(DomainErrorCode errorCode, string message)
        : base(errorCode, message)
    {
    }
}