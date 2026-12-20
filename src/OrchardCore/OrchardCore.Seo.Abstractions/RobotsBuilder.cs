using System.Runtime.CompilerServices;
using System.Text;

namespace OrchardCore.Seo;

/// <summary>
/// Builds the <c>robots.txt</c> file from groups of rules, one per user agent, and sitemap addresses, so that
/// several <see cref="IRobotsHandler"/> services can add rules to the same group.
/// </summary>
/// <remarks>
/// The file lists the comments added with <see cref="AddComment"/>, then the groups in the order they were created,
/// separated by an empty line, then the sitemaps. Lines end with a line feed.
/// </remarks>
public sealed class RobotsBuilder
{
    /// <summary>
    /// The user agent of the group that applies to every robot without a group of its own.
    /// </summary>
    public const string AllUserAgents = "*";

    internal const string UserAgentDirective = "User-agent";
    internal const string AllowDirective = "Allow";
    internal const string DisallowDirective = "Disallow";
    internal const string SitemapDirective = "Sitemap";
    internal const string CrawlDelayDirective = "Crawl-delay";

    private const char ByteOrderMark = '\uFEFF';

    private static readonly string[] LineSeparators = ["\r\n", "\r", "\n"];

    private readonly List<RobotsGroup> _groups = [];
    private readonly List<string> _sitemaps = [];
    private readonly List<string> _comments = [];

    /// <summary>
    /// Gets the groups, in the order they were created.
    /// </summary>
    public IReadOnlyList<RobotsGroup> Groups => _groups;

    /// <summary>
    /// Gets the addresses of the sitemaps.
    /// </summary>
    public IReadOnlyList<string> Sitemaps => _sitemaps;

    /// <summary>
    /// Gets the comments written at the top of the file.
    /// </summary>
    public IReadOnlyList<string> Comments => _comments;

    /// <summary>
    /// Gets the group of a user agent, and creates it when there is none.
    /// </summary>
    /// <param name="userAgent">The user agent, such as <c>Googlebot</c>, or <c>*</c> for every robot.</param>
    /// <returns>The group of the user agent.</returns>
    public RobotsGroup ForUserAgent(string userAgent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);
        ThrowIfMultiline(userAgent);

        userAgent = userAgent.Trim();

        var group = _groups.FirstOrDefault(g => string.Equals(g.UserAgent, userAgent, StringComparison.OrdinalIgnoreCase));

        if (group is null)
        {
            group = new RobotsGroup(userAgent);
            _groups.Add(group);
        }

        return group;
    }

    /// <summary>
    /// Gets the <c>*</c> group, which applies to every robot without a group of its own, and creates it when there is
    /// none.
    /// </summary>
    /// <returns>The <c>*</c> group.</returns>
    public RobotsGroup ForAllUserAgents()
        => ForUserAgent(AllUserAgents);

    /// <summary>
    /// Adds the address of a sitemap, unless it is already listed.
    /// </summary>
    /// <param name="url">The absolute address of the sitemap.</param>
    /// <returns>The builder.</returns>
    public RobotsBuilder AddSitemap(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        ThrowIfMultiline(url);

        url = url.Trim();

        if (!_sitemaps.Contains(url, StringComparer.Ordinal))
        {
            _sitemaps.Add(url);
        }

        return this;
    }

    /// <summary>
    /// Adds a comment at the top of the file.
    /// </summary>
    /// <param name="comment">The text of the comment, without the leading <c>#</c>.</param>
    /// <returns>The builder.</returns>
    public RobotsBuilder AddComment(string comment)
    {
        ThrowIfMultiline(comment);

        _comments.Add(comment?.Trim() ?? string.Empty);

        return this;
    }

    /// <summary>
    /// Adds the groups, rules, sitemaps and comments of a text written in the <c>robots.txt</c> format.
    /// </summary>
    /// <param name="content">The text, such as the rules typed by an administrator.</param>
    /// <param name="defaultUserAgent">
    /// The user agent of the rules written before any <c>User-agent</c> line, <c>*</c> by default.
    /// </param>
    /// <returns>The builder.</returns>
    /// <remarks>
    /// The rules following several consecutive <c>User-agent</c> lines are added to the group of each of these user
    /// agents, and the rules of a user agent that already has a group are added to that group. Robots combine the
    /// groups of the same user agent, so this keeps the meaning of the text. <c>Sitemap</c> lines are added to
    /// <see cref="Sitemaps"/>. Like the parser of Google, a line without a <c>:</c> separator is read as a rule when it
    /// has a name and a value separated by spaces, such as <c>Disallow /private</c>, and is skipped otherwise. The
    /// rules following a <c>User-agent</c> line without a value apply to no robot, so they are skipped.
    /// </remarks>
    public RobotsBuilder Parse(string content, string defaultUserAgent = AllUserAgents)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return this;
        }

        // The user agents of the current group, which is empty until the text has a 'User-agent' line.
        var userAgents = new List<string>();
        var inGroup = false;
        var readingUserAgents = false;

        // A line ends with a line feed, a carriage return, or both (RFC 9309, section 2.2).
        foreach (var rawLine in content.Split(LineSeparators, StringSplitOptions.None))
        {
            // A byte order mark isn't removed by Trim(), and would hide the name of the first line.
            var line = rawLine.Trim().TrimStart(ByteOrderMark).Trim();

            if (line.Length == 0)
            {
                continue;
            }

            if (line[0] == '#')
            {
                var comment = line[1..].Trim();

                if (!inGroup)
                {
                    AddComment(comment);
                }
                else
                {
                    foreach (var userAgent in userAgents)
                    {
                        ForUserAgent(userAgent).AddComment(comment);
                    }
                }

                continue;
            }

            if (!TrySplitLine(line, out var name, out var value))
            {
                continue;
            }

            if (string.Equals(name, UserAgentDirective, StringComparison.OrdinalIgnoreCase))
            {
                if (!readingUserAgents)
                {
                    userAgents.Clear();
                    readingUserAgents = true;
                    inGroup = true;
                }

                // A 'User-agent' line without a value starts a group that matches no robot.
                if (value.Length > 0)
                {
                    userAgents.Add(value);
                    ForUserAgent(value);
                }

                continue;
            }

            // A 'Sitemap' line doesn't belong to a group, so it doesn't end a run of 'User-agent' lines.
            if (string.Equals(name, SitemapDirective, StringComparison.OrdinalIgnoreCase))
            {
                if (value.Length > 0)
                {
                    AddSitemap(value);
                }

                continue;
            }

            readingUserAgents = false;

            if (!inGroup)
            {
                ForUserAgent(defaultUserAgent).AddRule(name, value);

                continue;
            }

            foreach (var userAgent in userAgents)
            {
                ForUserAgent(userAgent).AddRule(name, value);
            }
        }

        return this;
    }

    /// <summary>
    /// Writes the <c>robots.txt</c> file.
    /// </summary>
    /// <returns>The content of the file, empty when nothing was added.</returns>
    public string Build()
    {
        var content = new StringBuilder();

        foreach (var comment in _comments)
        {
            content.Append(new RobotsRule(null, comment)).Append('\n');
        }

        foreach (var group in _groups)
        {
            if (content.Length > 0)
            {
                content.Append('\n');
            }

            content.Append(UserAgentDirective).Append(": ").Append(group.UserAgent).Append('\n');

            foreach (var rule in group.Rules)
            {
                content.Append(rule).Append('\n');
            }
        }

        if (_sitemaps.Count > 0)
        {
            if (content.Length > 0)
            {
                content.Append('\n');
            }

            foreach (var sitemap in _sitemaps)
            {
                content.Append(SitemapDirective).Append(": ").Append(sitemap).Append('\n');
            }
        }

        return content.ToString();
    }

    private static bool TrySplitLine(string line, out string name, out string value)
    {
        var separator = line.IndexOf(':');

        if (separator > 0)
        {
            name = line[..separator].Trim();
            value = line[(separator + 1)..].Trim();

            return true;
        }

        if (separator < 0)
        {
            // Like the parser of Google, accept a name and a value separated by spaces, such as 'Disallow /private'.
            var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 2)
            {
                name = parts[0];
                value = parts[1];

                return true;
            }
        }

        name = null;
        value = null;

        return false;
    }

    internal static void ThrowIfMultiline(string value, [CallerArgumentExpression(nameof(value))] string paramName = null)
    {
        // A line break would write lines that the builder doesn't know about, such as another 'User-agent' line.
        if (value is not null && value.AsSpan().IndexOfAny('\r', '\n') >= 0)
        {
            throw new ArgumentException("The value can't contain a line break.", paramName);
        }
    }

    internal static string NormalizeDirective(string name)
    {
        foreach (var directive in (ReadOnlySpan<string>)[UserAgentDirective, AllowDirective, DisallowDirective, SitemapDirective, CrawlDelayDirective])
        {
            if (string.Equals(name, directive, StringComparison.OrdinalIgnoreCase))
            {
                return directive;
            }
        }

        return name;
    }
}
