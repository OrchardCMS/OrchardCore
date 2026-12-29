using OrchardCore.Rules;
using OrchardCore.Rules.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Rules;

public class ConditionGroupExtensionsTests
{
    [Theory]
    [InlineData("rule")]
    [InlineData("first")]
    [InlineData("ALL")]
    [InlineData("nested")]
    public void FindCondition_ExistingId_ReturnsCondition(string conditionId)
    {
        Assert.Equal(conditionId, CreateRule().FindCondition(conditionId)?.ConditionId, ignoreCase: true);
    }

    [Fact]
    public void FindConditionGroup_ConditionWithoutConditions_ReturnsNull()
    {
        var rule = CreateRule();

        Assert.Null(rule.FindConditionGroup("first"));
        Assert.Null(rule.FindConditionGroup("missing"));
        Assert.Equal("any", rule.FindConditionGroup("any").ConditionId);
    }

    [Fact]
    public void RemoveCondition_NestedCondition_RemovesItFromItsGroup()
    {
        var rule = CreateRule();

        Assert.True(rule.RemoveCondition("nested"));
        Assert.Equal("rule(first,all(any()))", Describe(rule));

        // The rule itself can't be removed.
        Assert.False(rule.RemoveCondition("rule"));
        Assert.False(rule.RemoveCondition("missing"));
    }

    [Theory]
    [InlineData("first", "any", 1, "rule(all(any(nested,first)))")]
    [InlineData("nested", "rule", 0, "rule(nested,first,all(any()))")]
    [InlineData("all", "rule", 0, "rule(all(any(nested)),first)")]
    [InlineData("first", "rule", 99, "rule(all(any(nested)),first)")]
    [InlineData("first", "rule", -1, "rule(first,all(any(nested)))")]
    public void MoveCondition_ExistingGroup_MovesCondition(string conditionId, string toGroupId, int toPosition, string expected)
    {
        var rule = CreateRule();

        Assert.True(rule.MoveCondition(conditionId, toGroupId, toPosition));
        Assert.Equal(expected, Describe(rule));
    }

    [Theory]
    [InlineData("missing", "rule")]
    [InlineData("first", "missing")]
    [InlineData("nested", "first")]
    [InlineData("rule", "all")]
    [InlineData("all", "all")]
    [InlineData("all", "any")]
    public void MoveCondition_InvalidMove_KeepsRule(string conditionId, string toGroupId)
    {
        var rule = CreateRule();

        Assert.False(rule.MoveCondition(conditionId, toGroupId, 0));
        Assert.Equal("rule(first,all(any(nested)))", Describe(rule));
    }

    private static Rule CreateRule() => new()
    {
        ConditionId = "rule",
        Conditions =
        [
            new BooleanCondition { ConditionId = "first" },
            new AllConditionGroup
            {
                ConditionId = "all",
                Conditions =
                [
                    new AnyConditionGroup
                    {
                        ConditionId = "any",
                        Conditions = [new BooleanCondition { ConditionId = "nested" }],
                    },
                ],
            },
        ],
    };

    private static string Describe(Condition condition)
        => condition is ConditionGroup group
            ? $"{group.ConditionId}({string.Join(',', group.Conditions.Select(Describe))})"
            : condition.ConditionId;
}
