using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;
using Stateless;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Domain.StateMachines;

public sealed class TaskStateMachine
{
    private enum Trigger
    {
        Schedule,   // Trigger to move a task from Backlog to Scheduled
        Start,      // Trigger to move a task from Scheduled to InProgress
        Complete,   // Trigger to move a task from InProgress to Completed
        MarkOverdue,// Trigger to move a task to Overdue from any state
        Cancel,     // Trigger to move a task to Cancelled from any state
        Unschedule, // Trigger to move a task from Schedule back to Backlog
        Reopen      // Trigger to move a task from Completed back to InProgress
    }

    private readonly StateMachine<TaskStatus, Trigger> _machine;

    public TaskStateMachine(TaskStatus initial)
    {
        State = initial;
        _machine = new StateMachine<TaskStatus, Trigger>(() => State, state => State = state);

        _machine.Configure(TaskStatus.Backlog)
            .Permit(Trigger.Schedule, TaskStatus.Scheduled)
            .Permit(Trigger.MarkOverdue, TaskStatus.Overdue)
            .Permit(Trigger.Cancel, TaskStatus.Cancelled);

        _machine.Configure(TaskStatus.Scheduled)
            .Permit(Trigger.Unschedule, TaskStatus.Backlog)
            .Permit(Trigger.Start, TaskStatus.InProgress)
            .Permit(Trigger.Complete, TaskStatus.Completed)
            .Permit(Trigger.MarkOverdue, TaskStatus.Overdue)
            .Permit(Trigger.Cancel, TaskStatus.Cancelled);

        _machine.Configure(TaskStatus.InProgress)
            .Permit(Trigger.Complete, TaskStatus.Completed)
            .Permit(Trigger.MarkOverdue, TaskStatus.Overdue)
            .Permit(Trigger.Cancel, TaskStatus.Cancelled);

        _machine.Configure(TaskStatus.Overdue)
            .Permit(Trigger.Schedule, TaskStatus.Scheduled)
            .Permit(Trigger.Complete, TaskStatus.Completed)
            .Permit(Trigger.Cancel, TaskStatus.Cancelled);

        _machine.Configure(TaskStatus.Completed)
            .Permit(Trigger.Reopen, TaskStatus.InProgress);

        _machine.Configure(TaskStatus.Cancelled);

        _machine.OnUnhandledTrigger((state, trigger) =>
            throw new InvalidStateTransitionException(nameof(ScheduleTask),
                state.ToString(),
                trigger.ToString()));
    }

    public TaskStatus State { get; private set; }
    public IEnumerable<string> GetPermittedActions()
        => _machine.GetPermittedTriggers().Select(t => t.ToString());

    public void Schedule() => _machine.Fire(Trigger.Schedule);
    public void Unschedule() => _machine.Fire(Trigger.Unschedule);

    public void Start() => _machine.Fire(Trigger.Start);

    public void Complete() => _machine.Fire(Trigger.Complete);

    public void MarkOverdue() => _machine.Fire(Trigger.MarkOverdue);

    public void Cancel() => _machine.Fire(Trigger.Cancel);
    
    public void Reopen() => _machine.Fire(Trigger.Reopen);
}
