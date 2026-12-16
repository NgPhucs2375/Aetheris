using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Domain.Tests;

public class BudgetStateMachineTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(740)]
    public void Below_75_percent_is_healthy(int spent)
    {
        Assert.Equal(BudgetState.Healthy, BudgetStateMachine.Evaluate(BudgetState.Healthy, spent, 1000).CurrentState);
    }

    [Theory]
    [InlineData(750)]
    [InlineData(999)]
    public void From_75_to_below_100_percent_is_warning(int spent)
    {
        Assert.Equal(BudgetState.Warning, BudgetStateMachine.Evaluate(BudgetState.Healthy, spent, 1000).CurrentState);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(1500)]
    public void At_or_above_100_percent_is_exceeded(int spent)
    {
        Assert.Equal(BudgetState.Exceeded, BudgetStateMachine.Evaluate(BudgetState.Warning, spent, 1000).CurrentState);
    }

    [Fact]
    public void Spending_can_drop_back_to_healthy()
    {
        Assert.Equal(BudgetState.Healthy, BudgetStateMachine.Evaluate(BudgetState.Exceeded, 500, 1000).CurrentState);
    }

    [Fact]
    public void Increased_limit_can_downgrade_warning_to_healthy()
    {
        Assert.Equal(BudgetState.Healthy, BudgetStateMachine.Evaluate(BudgetState.Warning, 740, 1000).CurrentState);
    }

    [Fact]
    public void Missing_limit_keeps_budget_healthy()
    {
        Assert.Equal(BudgetState.Healthy, BudgetStateMachine.Evaluate(BudgetState.Warning, 500, 0).CurrentState);
    }
}
