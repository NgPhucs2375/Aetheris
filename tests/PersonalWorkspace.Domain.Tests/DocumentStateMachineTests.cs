using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Domain.Tests;

public class DocumentStateMachineTests
{
    [Fact]
    public void Draft_can_be_secured()
    {
        var machine = new DocumentStateMachine(DocumentStatus.Draft);

        machine.Secure();

        Assert.Equal(DocumentStatus.Secured, machine.State);
    }

    [Fact]
    public void Draft_cannot_be_archived_without_securing()
    {
        var machine = new DocumentStateMachine(DocumentStatus.Draft);

        Assert.Throws<InvalidStateTransitionException>(machine.Archive);
    }

    [Fact]
    public void Secured_const_document_can_be_archived()
    {
        var machine = new DocumentStateMachine(DocumentStatus.Secured);

        machine.Archive();

        Assert.Equal(DocumentStatus.Archived, machine.State);
    }

    [Fact]
    public void Secured_document_cannot_be_secured_twice()
    {
        var machine = new DocumentStateMachine(DocumentStatus.Secured);

        Assert.Throws<InvalidStateTransitionException>(machine.Secure);
    }

    [Fact]
    public void Purged_document_is_terminal()
    {
        var machine = new DocumentStateMachine(DocumentStatus.Archived);

        machine.Purge();
        Assert.Equal(DocumentStatus.Purged, machine.State);

        Assert.Throws<InvalidStateTransitionException>(machine.Archive);
    }
}
