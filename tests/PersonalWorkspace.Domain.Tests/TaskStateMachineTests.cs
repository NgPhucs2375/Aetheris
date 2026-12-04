using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Domain.Tests;

public class TaskStateMachineTests
{
    [Fact]
    public void Backlog_task_can_be_scheduled()
    {
        var machine = new TaskStateMachine(TaskStatus.Backlog);

        machine.Schedule();

        Assert.Equal(TaskStatus.Scheduled, machine.State);
    }

    [Fact]
    public void Backlog_task_cannot_start_without_schedule()
    {
        var machine = new TaskStateMachine(TaskStatus.Backlog);

        Assert.Throws<InvalidStateTransitionException>(machine.Start);
    }

    [Fact]
    public void Scheduled_task_goes_in_progress_then_completed()
    {
        var machine = new TaskStateMachine(TaskStatus.Scheduled);

        machine.Start();
        Assert.Equal(TaskStatus.InProgress, machine.State);

        machine.Complete();
        Assert.Equal(TaskStatus.Completed, machine.State);
    }

    [Fact]
    public void Scheduled_task_cannot_complete_directly()
    {
        var machine = new TaskStateMachine(TaskStatus.Scheduled);

        Assert.Throws<InvalidStateTransitionException>(machine.Complete);
    }

    [Fact]
    public void Scheduled_task_can_become_overdue_and_be_rescheduled()
    {
        var machine = new TaskStateMachine(TaskStatus.Scheduled);

        machine.MarkOverdue();
        Assert.Equal(TaskStatus.Overdue, machine.State);

        machine.Schedule();
        Assert.Equal(TaskStatus.Scheduled, machine.State);
    }

    [Fact]
    public void Completed_task_is_terminal()
    {
        var machine = new TaskStateMachine(TaskStatus.Completed);

        Assert.Throws<InvalidStateTransitionException>(machine.Start);
        Assert.Throws<InvalidStateTransitionException>(machine.MarkOverdue);
    }

    [Fact]
    public void Backlog_task_past_due_can_become_overdue()
    {
        var machine = new TaskStateMachine(TaskStatus.Backlog);

        machine.MarkOverdue();

        Assert.Equal(TaskStatus.Overdue, machine.State);
    }

    [Fact]
    public void Any_active_state_can_be_cancelled()
    {
        var machine = new TaskStateMachine(TaskStatus.InProgress);

        machine.Cancel();

        Assert.Equal(TaskStatus.Cancelled, machine.State);
    }
}
