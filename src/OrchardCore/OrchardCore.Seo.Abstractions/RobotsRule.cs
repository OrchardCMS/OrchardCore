namespace OrchardCore.Seo;

/// <summary>
/// A line of a <see cref="RobotsGroup"/>: a rule such as <c>Disallow: /admin</c>, or a comment.
/// </summary>
public sealed class RobotsRule
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RobotsRule"/> class.
    /// </summary>
    /// <param name="name">The name of the rule, such as <c>Disallow</c>, or <see langword="null"/> for a comment.</param>
    /// <param name="value">The value of the rule, or the text of the comment.</param>
    public RobotsRule(string name, string value)
    {
        Name = name;
        Value = value ?? string.Empty;
    }

    /// <summary>
    /// Gets the name of the rule, such as <c>Allow</c>, <c>Disallow</c> or <c>Crawl-delay</c>, or <see langword="null"/>
    /// when the line is a comment.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the value of the rule, such as a path, or the text of the comment.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets whether the line is a comment.
    /// </summary>
    public bool IsComment => Name is null;

    /// <inheritdoc/>
    public override string ToString()
        => IsComment
        ? (string.IsNullOrEmpty(Value) ? "#" : $"# {Value}")
        : (string.IsNullOrEmpty(Value) ? $"{Name}:" : $"{Name}: {Value}");
}
