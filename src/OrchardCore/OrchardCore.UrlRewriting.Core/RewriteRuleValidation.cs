using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;
using OrchardCore.UrlRewriting.Models;

namespace OrchardCore.UrlRewriting;

internal static class RewriteRuleValidation
{
    internal static void Validate(RewriteValidateResult result, string pattern, string substitution,
        QueryStringPolicy queryStringPolicy, IStringLocalizer localizer, RedirectType? redirectType = null)
    {
        // Both values are written as arguments of an Apache RewriteRule directive, one per line. A control character
        // such as a line break would add another directive, and an unquoted space would add another argument, which the
        // parser rejects.
        if (string.IsNullOrWhiteSpace(pattern))
        {
            result.Fail(new ValidationResult(localizer["The match URL pattern is required."], ["Pattern"]));
        }
        else if (pattern.Any(char.IsControl) || !PatternHelper.IsValidMatchPattern(pattern))
        {
            result.Fail(new ValidationResult(localizer["A valid match URL pattern is required."], ["Pattern"]));
        }

        if (string.IsNullOrWhiteSpace(substitution))
        {
            result.Fail(new ValidationResult(localizer["The substitution URL pattern is required."], ["SubstitutionPattern"]));
        }
        else if (substitution.Any(char.IsControl) || !PatternHelper.IsValidSubstitutionPattern(substitution))
        {
            result.Fail(new ValidationResult(localizer["A valid substitution URL pattern is required."], ["SubstitutionPattern"]));
        }

        if (!Enum.IsDefined(queryStringPolicy))
        {
            result.Fail(new ValidationResult(localizer["Select a valid query string policy."], ["QueryStringPolicy"]));
        }

        if (redirectType.HasValue && !Enum.IsDefined(redirectType.Value))
        {
            result.Fail(new ValidationResult(localizer["Select a valid redirect status."], ["RedirectType"]));
        }
    }
}
