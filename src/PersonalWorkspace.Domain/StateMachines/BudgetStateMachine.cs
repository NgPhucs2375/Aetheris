using PersonalWorkspace.Domain.Enums;
using Stateless;

namespace PersonalWorkspace.Domain.StateMachines;
public readonly record struct BudgetEvaluationResult(
    BudgetState PreviousState,
    BudgetState CurrentState,
    decimal Ratio,
    bool IsEscalated);
public static class BudgetStateMachine
{
    
    private enum Trigger
    {
        Recalculate
    }

    public static BudgetEvaluationResult Evaluate(BudgetState current, decimal spent, decimal limit)
    {
        if (limit <= 0m)
        {
            return new BudgetEvaluationResult(current, BudgetState.Healthy, 0m, false);
        }

        var ratio = spent / limit;
        var state = current;
        var machine = new StateMachine<BudgetState, Trigger>(() => state, next => state = next);

        machine.Configure(BudgetState.Healthy)
            .PermitIf(Trigger.Recalculate, BudgetState.Exceeded, () => ratio >= 1m)
            .PermitIf(Trigger.Recalculate, BudgetState.Warning, () => ratio >= 0.75m && ratio < 1m);

        machine.Configure(BudgetState.Warning)
            .PermitIf(Trigger.Recalculate, BudgetState.Exceeded, () => ratio >= 1m)
            .PermitIf(Trigger.Recalculate, BudgetState.Healthy, () => ratio < 0.75m);

        machine.Configure(BudgetState.Exceeded)
            .PermitIf(Trigger.Recalculate, BudgetState.Healthy, () => ratio < 0.75m)
            .PermitIf(Trigger.Recalculate, BudgetState.Warning, () => ratio >= 0.75m && ratio < 1m);

        if (machine.CanFire(Trigger.Recalculate))
        {
            machine.Fire(Trigger.Recalculate);
        }

        var isEscalated = state > current;
        return new BudgetEvaluationResult(current, state, ratio, isEscalated);
    }
}
