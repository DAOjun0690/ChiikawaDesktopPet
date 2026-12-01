using System.Collections.Generic;
using ChiikawaDesktopPet.Core;
using Xunit;

public class BehaviorPlannerActionTests
{
    private sealed class FixedRandomSource : IRandomSource
    {
        private readonly Queue<int> _values;
        public FixedRandomSource(params int[] values) => _values = new Queue<int>(values);
        public int Next(int minInclusive, int maxExclusive) => _values.Dequeue();
    }

    [Theory]
    [InlineData(0, AutonomousActionKind.Jump)]
    [InlineData(9, AutonomousActionKind.Jump)]
    [InlineData(10, AutonomousActionKind.Walk)]
    [InlineData(44, AutonomousActionKind.Walk)]
    [InlineData(45, AutonomousActionKind.Talk)]
    [InlineData(59, AutonomousActionKind.Talk)]
    [InlineData(95, AutonomousActionKind.NoOp)]
    [InlineData(99, AutonomousActionKind.NoOp)]
    public void ChooseAutonomousAction_UsesLayeredRollBoundaries(int roll, AutonomousActionKind expectedKind)
    {
        var random = new FixedRandomSource(roll);
        var result = BehaviorPlanner.ChooseAutonomousAction(new List<string> { "dance" }, random);
        Assert.Equal(expectedKind, result.Kind);
    }

    [Fact]
    public void ChooseAutonomousAction_MidRangeRoll_PicksNamedAnimation()
    {
        // roll=60 selects the "other animation" branch, then a second roll picks index 1 ("tapdance").
        var random = new FixedRandomSource(60, 1);
        var result = BehaviorPlanner.ChooseAutonomousAction(new List<string> { "dance", "tapdance" }, random);
        Assert.Equal(AutonomousActionKind.PlayAnimation, result.Kind);
        Assert.Equal("tapdance", result.AnimationName);
    }

    [Fact]
    public void ChooseAutonomousAction_MidRangeRoll_EmptyAnimationList_IsNoOp()
    {
        // Matches Hachiware's real asset set: no named animations besides walkleft/jump.
        var random = new FixedRandomSource(70);
        var result = BehaviorPlanner.ChooseAutonomousAction(new List<string>(), random);
        Assert.Equal(AutonomousActionKind.NoOp, result.Kind);
    }

    [Fact]
    public void NextIdleIntervalMs_ReturnsValueFromRandomSource()
    {
        var random = new FixedRandomSource(4321);
        Assert.Equal(4321, BehaviorPlanner.NextIdleIntervalMs(random));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(9)]
    public void ChooseAutonomousAction_WhenJumpDisabled_ReturnsNoOpForJumpRolls(int roll)
    {
        var random = new FixedRandomSource(roll);
        var result = BehaviorPlanner.ChooseAutonomousAction(new List<string> { "dance" }, random, allowJump: false);
        Assert.Equal(AutonomousActionKind.NoOp, result.Kind);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(44)]
    public void ChooseAutonomousAction_WhenWalkDisabled_RedirectsWalkRollsToInPlaceAnimation(int roll)
    {
        var random = new FixedRandomSource(roll, 1);
        var result = BehaviorPlanner.ChooseAutonomousAction(new List<string> { "dance", "tapdance" }, random, allowWalk: false);
        Assert.Equal(AutonomousActionKind.PlayAnimation, result.Kind);
        Assert.Equal("tapdance", result.AnimationName);
    }

    [Fact]
    public void ChooseAutonomousAction_WhenWalkDisabledAndNoOtherAnimations_ReturnsNoOp()
    {
        var random = new FixedRandomSource(20);
        var result = BehaviorPlanner.ChooseAutonomousAction(new List<string>(), random, allowWalk: false);
        Assert.Equal(AutonomousActionKind.NoOp, result.Kind);
    }
}

