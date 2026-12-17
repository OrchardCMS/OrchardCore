namespace OrchardCore.Environment.Shell.Models;

/// <summary>
/// Provides options for validating features through profiles.
/// </summary>
public class FeatureProfilesRuleOptions
{
    public Dictionary<string, Func<string, string, (bool IsMatch, bool IsAllowed)>> Rules = new(StringComparer.OrdinalIgnoreCase);
}
