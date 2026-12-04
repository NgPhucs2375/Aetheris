using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;
using Stateless;

namespace PersonalWorkspace.Domain.StateMachines;

public sealed class DocumentStateMachine
{
    private enum Trigger
    {
        Secure,
        Archive,
        Purge
    }

    private readonly StateMachine<DocumentStatus, Trigger> _machine;

    public DocumentStateMachine(DocumentStatus initial)
    {
        State = initial;
        _machine = new StateMachine<DocumentStatus, Trigger>(() => State, state => State = state);

        _machine.Configure(DocumentStatus.Draft)
            .Permit(Trigger.Secure, DocumentStatus.Secured)
            .Permit(Trigger.Purge, DocumentStatus.Purged);

        _machine.Configure(DocumentStatus.Secured)
            .Permit(Trigger.Archive, DocumentStatus.Archived)
            .Permit(Trigger.Purge, DocumentStatus.Purged);

        _machine.Configure(DocumentStatus.Archived)
            .Permit(Trigger.Purge, DocumentStatus.Purged);

        _machine.Configure(DocumentStatus.Purged);

        _machine.OnUnhandledTrigger((state, trigger) =>
            throw new InvalidStateTransitionException($"Cannot {trigger} a document in state {state}."));
    }

    public DocumentStatus State { get; private set; }

    public void Secure() => _machine.Fire(Trigger.Secure);

    public void Archive() => _machine.Fire(Trigger.Archive);

    public void Purge() => _machine.Fire(Trigger.Purge);
}
