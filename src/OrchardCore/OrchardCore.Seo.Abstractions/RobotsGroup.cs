namespace OrchardCore.Seo;

/// <summary>
/// The rules that the robots of a user agent follow, written in the <c>robots.txt</c> file after a
/// <c>User-agent</c> line.
/// </summary>
/// <remarks>
/// A robot follows only the most specific group that matches it, the <c>*</c> group when no other group does.
/// </remarks>
public sealed class RobotsGroup
{
    private readonly List<RobotsRule> _rules = [];

    internal RobotsGroup(string userAgent)
    {
        UserAgent = userAgent;
    }

    /// <summary>
    /// Gets the user agent of the group, <c>*</c> for every robot.
    /// </summary>
    public string UserAgent { get; }

    /// <summary>
    /// Gets the rules and comments of the group, in the order they were added.
    /// </summary>
    public IReadOnlyList<RobotsRule> Rules => _rules;

    /// <summary>
    /// Adds an <c>Allow</c> rule, letting the robots visit the paths that start with <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The path, such as <c>/blog</c>.</param>
    /// <returns>The group.</returns>
    public RobotsGroup Allow(string path)
        => AddRule(RobotsBuilder.AllowDirective, path);

    /// <summary>
    /// Adds a <c>Disallow</c> rule, keeping the robots out of the paths that start with <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The path, such as <c>/admin</c>. An empty path disallows nothing.</param>
    /// <returns>The group.</returns>
    public RobotsGroup Disallow(string path)
        => AddRule(RobotsBuilder.DisallowDirective, path);

    /// <summary>
    /// Adds a rule, unless the group already has the same rule.
    /// </summary>
    /// <param name="name">The name of the rule, such as <c>Crawl-delay</c>.</param>
    /// <param name="value">The value of the rule.</param>
    /// <returns>The group.</returns>
    /// <exception cref="ArgumentException">
    /// The name is empty, or is <c>User-agent</c> or <c>Sitemap</c>, which aren't rules of a group, or the name or the
    /// value contains a line break.
    /// </exception>
    public RobotsGroup AddRule(string name, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        RobotsBuilder.ThrowIfMultiline(name);
        RobotsBuilder.ThrowIfMultiline(value);

        var rule = new RobotsRule(RobotsBuilder.NormalizeDirective(name.Trim()), value?.Trim());

        if (rule.Name is RobotsBuilder.UserAgentDirective or RobotsBuilder.SitemapDirective)
        {
            throw new ArgumentException(
                $"A '{rule.Name}' line can't be added as a rule of a group. Use '{nameof(RobotsBuilder)}.{nameof(RobotsBuilder.ForUserAgent)}' or '{nameof(RobotsBuilder)}.{nameof(RobotsBuilder.AddSitemap)}' instead.",
                nameof(name));
        }

        if (!_rules.Any(r => !r.IsComment
            && string.Equals(r.Name, rule.Name, StringComparison.OrdinalIgnoreCase)
            && string.Equals(r.Value, rule.Value, StringComparison.Ordinal)))
        {
            _rules.Add(rule);
        }

        return this;
    }

    /// <summary>
    /// Adds a comment line to the group.
    /// </summary>
    /// <param name="comment">The text of the comment, without the leading <c>#</c>.</param>
    /// <returns>The group.</returns>
    public RobotsGroup AddComment(string comment)
    {
        RobotsBuilder.ThrowIfMultiline(comment);

        _rules.Add(new RobotsRule(null, comment?.Trim()));

        return this;
    }
}
