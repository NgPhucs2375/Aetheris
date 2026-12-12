using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using Stateless;

namespace PersonalWorkspace.Domain.StateMachines;

public sealed class DocumentStateMachine
{
    private enum Trigger
    {
        Secure,    // Trigger to move a document from Draft to Secured
        Archive,   // Trigger to move a document from Secured to Archived
        Purge,     // Trigger to move a document to Purged from any state
        Unarchive  // Trigger to move a document from Archived back to Secured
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
            .Permit(Trigger.Unarchive, DocumentStatus.Secured)
            .Permit(Trigger.Purge, DocumentStatus.Purged);

        _machine.Configure(DocumentStatus.Purged);

        _machine.OnUnhandledTrigger((state, trigger) =>
            throw new InvalidStateTransitionException(
                nameof(VaultDocument),
                state.ToString(),
                trigger.ToString()));
    }
    public DocumentStatus State { get; private set; }
    public IEnumerable<string> GetPermittedActions()
            => _machine.GetPermittedTriggers().Select(t => t.ToString());

    public void Secure() => _machine.Fire(Trigger.Secure);

    public void Archive() => _machine.Fire(Trigger.Archive);

    public void Unarchive() => _machine.Fire(Trigger.Unarchive);

    public void Purge() => _machine.Fire(Trigger.Purge);
}
