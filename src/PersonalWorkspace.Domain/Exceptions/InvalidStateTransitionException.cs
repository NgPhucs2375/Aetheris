using PersonalWorkspace.Domain.Enums.Exceptions;

namespace PersonalWorkspace.Domain.Exceptions;

public class InvalidStateTransitionException : DomainException
{
    public string EntityName { get; }
    public string CurrentState { get; }
    public string AttemptedTrigger { get; }
    public InvalidStateTransitionException(string entityName, string currentState, string trigger)
        : base(
            DomainErrorCode.InvalidStateTransition,
            $"Cannot {trigger} {entityName} in state {currentState}.")
    {
        EntityName = entityName;
        CurrentState = currentState;
        AttemptedTrigger = trigger;
    }
}
