using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;
using Stateless;
using TaskStatus = PersonalWorkspace.Domain.Enums.TaskStatus;

namespace PersonalWorkspace.Domain.StateMachines;

public sealed class TaskStateMachine
{
    private enum Trigger
    {
        Schedule,
        Start,
        Complete,
        MarkOverdue,
        Cancel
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
            .Permit(Trigger.Start, TaskStatus.InProgress)
            .Permit(Trigger.MarkOverdue, TaskStatus.Overdue)
            .Permit(Trigger.Cancel, TaskStatus.Cancelled);

        _machine.Configure(TaskStatus.InProgress)
            .Permit(Trigger.Complete, TaskStatus.Completed)
            .Permit(Trigger.MarkOverdue, TaskStatus.Overdue)
            .Permit(Trigger.Cancel, TaskStatus.Cancelled);

        _machine.Configure(TaskStatus.Overdue)
            .Permit(Trigger.Schedule, TaskStatus.Scheduled)
            .Permit(Trigger.Cancel, TaskStatus.Cancelled);

        _machine.Configure(TaskStatus.Completed);
        _machine.Configure(TaskStatus.Cancelled);

        _machine.OnUnhandledTrigger((state, trigger) =>
            throw new InvalidStateTransitionException($"Cannot {trigger} a task in state {state}."));
    }

    public TaskStatus State { get; private set; }

    public void Schedule() => _machine.Fire(Trigger.Schedule);

    public void Start() => _machine.Fire(Trigger.Start);

    public void Complete() => _machine.Fire(Trigger.Complete);

    public void MarkOverdue() => _machine.Fire(Trigger.MarkOverdue);

    public void Cancel() => _machine.Fire(Trigger.Cancel);
}
