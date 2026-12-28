using Microsoft.AspNetCore.Rewrite;
using OrchardCore.Localization;
using OrchardCore.UrlRewriting.Models;

namespace OrchardCore.UrlRewriting;

/// <summary>
/// Configures the rewrite options from the rules of a source. What describes the source, its display name and its
/// description, is static, so the sources can be listed without creating them, and are translated for the current culture
/// when they are shown. Register an implementation with <c>services.AddRewriteRuleSource&lt;TSource&gt;(name)</c>.
/// Because the interface has static abstract members, C# doesn't accept it as a type argument: resolve a source with
/// <c>GetKeyedRewriteRuleSource(name)</c> rather than <c>GetKeyedService&lt;IUrlRewriteRuleSource&gt;(name)</c>.
/// </summary>
public interface IUrlRewriteRuleSource
{
    /// <summary>
    /// Gets the display name of the rule source, to localize with <c>IStringLocalizerFactory.Localize</c>.
    /// </summary>
    static abstract LocalizationSource DisplayName { get; }

    /// <summary>
    /// Gets the description of the rule source, to localize with <c>IStringLocalizerFactory.Localize</c>. It provides
    /// more information about the source and its purpose, and is shown where users select the source of a rule.
    /// </summary>
    static abstract LocalizationSource Description { get; }

    /// <summary>
    /// Gets the unique technical name of the rule source.
    /// <para>
    /// This name is used to identify the source of the URL rewrite rules. 
    /// It should be unique across different sources to avoid conflicts.
    /// </para>
    /// </summary>
    string TechnicalName { get; }

    /// <summary>
    /// Configures the rewrite options for a specific URL rewrite rule.
    /// <para>
    /// This method is called to apply the settings and configurations specific to the 
    /// URL rewrite rule defined by the <paramref name="rule"/> parameter. 
    /// The <paramref name="options"/> parameter can be used to set various rewrite options, 
    /// such as the URL patterns to match or the actions to take on matches.
    /// </para>
    /// </summary>
    /// <param name="options">The rewrite options to configure.</param>
    /// <param name="rule">The specific URL rewrite rule to configure.</param>
    void Configure(RewriteOptions options, RewriteRule rule);
}
