namespace OrchardCore.Rules;

/// <summary>
/// Finds and edits the conditions of a <see cref="Rule"/>, or of any <see cref="ConditionGroup"/>, wherever it is stored.
/// </summary>
public static class ConditionGroupExtensions
{
    /// <summary>
    /// Finds a condition by its identifier, in the group and its nested groups. The group itself is returned when it has
    /// the identifier.
    /// </summary>
    /// <param name="group">The group to search.</param>
    /// <param name="conditionId">The <see cref="Condition.ConditionId"/> to find.</param>
    /// <returns>The condition, or <see langword="null"/> when there is none with this identifier.</returns>
    public static Condition FindCondition(this ConditionGroup group, string conditionId)
    {
        ArgumentNullException.ThrowIfNull(group);

        if (HasId(group, conditionId))
        {
            return group;
        }

        foreach (var condition in group.Conditions)
        {
            var result = condition is ConditionGroup nestedGroup
                ? nestedGroup.FindCondition(conditionId)
                : HasId(condition, conditionId) ? condition : null;

            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds a group of conditions by its identifier, in the group and its nested groups. The group itself is returned
    /// when it has the identifier.
    /// </summary>
    /// <param name="group">The group to search.</param>
    /// <param name="conditionGroupId">The <see cref="Condition.ConditionId"/> of the group to find.</param>
    /// <returns>The group, or <see langword="null"/> when there is none with this identifier.</returns>
    public static ConditionGroup FindConditionGroup(this ConditionGroup group, string conditionGroupId)
    {
        ArgumentNullException.ThrowIfNull(group);

        if (HasId(group, conditionGroupId))
        {
            return group;
        }

        foreach (var nestedGroup in group.Conditions.OfType<ConditionGroup>())
        {
            var result = nestedGroup.FindConditionGroup(conditionGroupId);

            if (result is not null)
            {
                return result;
            }
        }

        return null;
    }

    /// <summary>
    /// Removes a condition, with the conditions it contains, from the group or the nested group holding it.
    /// </summary>
    /// <param name="group">The group to search.</param>
    /// <param name="conditionId">The <see cref="Condition.ConditionId"/> of the condition to remove.</param>
    /// <returns><see langword="true"/> when the condition was found and removed.</returns>
    public static bool RemoveCondition(this ConditionGroup group, string conditionId)
    {
        var parent = FindParent(group, conditionId);

        return parent is not null && parent.Conditions.Remove(parent.Conditions.First(condition => HasId(condition, conditionId)));
    }

    /// <summary>
    /// Moves a condition to a position of the same or another group.
    /// </summary>
    /// <param name="group">The group to search.</param>
    /// <param name="conditionId">The <see cref="Condition.ConditionId"/> of the condition to move.</param>
    /// <param name="toConditionGroupId">The <see cref="Condition.ConditionId"/> of the group to move the condition to.</param>
    /// <param name="toPosition">The index of the condition in the group it is moved to, limited to the existing positions.</param>
    /// <returns>
    /// <see langword="true"/> when the condition was moved, <see langword="false"/> when the condition or the group is not
    /// found, or when the condition is a group that would be moved into itself.
    /// </returns>
    public static bool MoveCondition(this ConditionGroup group, string conditionId, string toConditionGroupId, int toPosition)
    {
        var parent = FindParent(group, conditionId);
        var toGroup = group.FindConditionGroup(toConditionGroupId);

        if (parent is null || toGroup is null)
        {
            return false;
        }

        var condition = parent.Conditions.First(condition => HasId(condition, conditionId));

        if (condition is ConditionGroup movedGroup && movedGroup.FindConditionGroup(toConditionGroupId) is not null)
        {
            return false;
        }

        parent.Conditions.Remove(condition);
        toGroup.Conditions.Insert(Math.Clamp(toPosition, 0, toGroup.Conditions.Count), condition);

        return true;
    }

    private static ConditionGroup FindParent(ConditionGroup group, string conditionId)
    {
        ArgumentNullException.ThrowIfNull(group);

        foreach (var condition in group.Conditions)
        {
            if (HasId(condition, conditionId))
            {
                return group;
            }

            if (condition is ConditionGroup nestedGroup && FindParent(nestedGroup, conditionId) is { } parent)
            {
                return parent;
            }
        }

        return null;
    }

    private static bool HasId(Condition condition, string conditionId)
    {
        return string.Equals(condition.ConditionId, conditionId, StringComparison.OrdinalIgnoreCase);
    }
}
