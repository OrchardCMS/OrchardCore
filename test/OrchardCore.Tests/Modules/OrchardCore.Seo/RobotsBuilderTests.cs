using OrchardCore.Seo;

namespace OrchardCore.Tests.Modules.OrchardCore.Seo;

public class RobotsBuilderTests
{
    [Fact]
    public void Build_Empty_ReturnsEmptyString()
    {
        Assert.Equal(string.Empty, new RobotsBuilder().Build());
    }

    [Fact]
    public void Build_GroupsAndSitemaps_WritesGroupsThenSitemaps()
    {
        // Arrange
        var builder = new RobotsBuilder();

        builder.AddSitemap("https://localhost/sitemap.xml");
        builder.ForAllUserAgents().Disallow("/Admin").Allow("/Admin/public");
        builder.ForUserAgent("ExampleBot").Disallow("/");

        // Act
        var content = builder.Build();

        // Assert
        Assert.Equal(
            """
            User-agent: *
            Disallow: /Admin
            Allow: /Admin/public

            User-agent: ExampleBot
            Disallow: /

            Sitemap: https://localhost/sitemap.xml

            """.ReplaceLineEndings("\n"),
            content);
    }

    [Fact]
    public void ForUserAgent_SameUserAgent_ReturnsSameGroup()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        var first = builder.ForUserAgent("Googlebot");
        var second = builder.ForUserAgent(" googlebot ");

        // Assert
        Assert.Same(first, second);
        Assert.Single(builder.Groups);
    }

    [Fact]
    public void AddRule_SameRule_IsAddedOnce()
    {
        // Arrange
        var group = new RobotsBuilder().ForAllUserAgents();

        // Act
        group.Disallow("/Admin").AddRule("disallow", " /Admin ").Disallow("/admin");

        // Assert
        Assert.Equal(["Disallow: /Admin", "Disallow: /admin"], group.Rules.Select(r => r.ToString()));
    }

    [Theory]
    [InlineData("User-agent")]
    [InlineData("sitemap")]
    public void AddRule_UserAgentOrSitemap_Throws(string name)
    {
        var group = new RobotsBuilder().ForAllUserAgents();

        Assert.Throws<ArgumentException>(() => group.AddRule(name, "value"));
        Assert.Empty(group.Rules);
    }

    [Fact]
    public void AddSitemap_SameAddress_IsAddedOnce()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.AddSitemap("https://localhost/sitemap.xml").AddSitemap(" https://localhost/sitemap.xml ");

        // Assert
        Assert.Single(builder.Sitemaps);
    }

    [Fact]
    public void Parse_RulesWithoutUserAgent_AreAddedToDefaultGroup()
    {
        // Arrange
        var builder = new RobotsBuilder();
        builder.ForAllUserAgents().Disallow("/Admin");

        // Act
        builder.Parse("Disallow: /search\r\nDisallow: /Admin\r\n");

        // Assert
        Assert.Equal(
            """
            User-agent: *
            Disallow: /Admin
            Disallow: /search

            """.ReplaceLineEndings("\n"),
            builder.Build());
    }

    [Fact]
    public void Parse_GroupOfExistingUserAgent_IsMergedIntoThatGroup()
    {
        // Arrange
        var builder = new RobotsBuilder();
        builder.ForAllUserAgents().Disallow("/Admin");

        // Act
        builder.Parse(
            """
            User-agent: ExampleBot
            Disallow: /

            user-agent: *
            disallow: /private
            """);

        // Assert
        Assert.Equal(
            """
            User-agent: *
            Disallow: /Admin
            Disallow: /private

            User-agent: ExampleBot
            Disallow: /

            """.ReplaceLineEndings("\n"),
            builder.Build());
    }

    [Fact]
    public void Parse_ConsecutiveUserAgents_AddRulesToEachGroup()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse(
            """
            User-agent: BotA
            User-agent: BotB
            Disallow: /shared
            Crawl-delay: 10
            User-agent: BotC
            Disallow: /c
            """);

        // Assert
        Assert.Equal(["BotA", "BotB", "BotC"], builder.Groups.Select(g => g.UserAgent));
        Assert.Equal(["Disallow: /shared", "Crawl-delay: 10"], builder.Groups[0].Rules.Select(r => r.ToString()));
        Assert.Equal(["Disallow: /shared", "Crawl-delay: 10"], builder.Groups[1].Rules.Select(r => r.ToString()));
        Assert.Equal(["Disallow: /c"], builder.Groups[2].Rules.Select(r => r.ToString()));
    }

    [Fact]
    public void Parse_SitemapsCommentsAndInvalidLines_AreHandled()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse(
            """
            # Rules of the site
            Sitemap: https://localhost/sitemap.xml
            User-agent: *
            # Keep robots out of the search
            Disallow: /search
            this line has no separator
            Disallow:
            """);

        // Assert
        Assert.Equal(
            """
            # Rules of the site

            User-agent: *
            # Keep robots out of the search
            Disallow: /search
            Disallow:

            Sitemap: https://localhost/sitemap.xml

            """.ReplaceLineEndings("\n"),
            builder.Build());
    }

    [Fact]
    public void Parse_NameAndValueSeparatedBySpaces_IsReadAsRule()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse("User-agent: *\nDisallow /private\nnot a rule\n");

        // Assert
        Assert.Equal("User-agent: *\nDisallow: /private\n", builder.Build());
    }

    [Fact]
    public void Parse_UserAgentWithoutValue_SkipsItsRules()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse("User-agent: BotA\nDisallow: /a\nUser-agent:\nDisallow: /b\n");

        // Assert
        Assert.Equal("User-agent: BotA\nDisallow: /a\n", builder.Build());
    }

    [Fact]
    public void Parse_ByteOrderMark_IsIgnored()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse("\uFEFFUser-agent: BadBot\nDisallow: /\n");

        // Assert
        Assert.Equal("User-agent: BadBot\nDisallow: /\n", builder.Build());
    }

    [Theory]
    [InlineData("User-agent: BadBot\r\nDisallow: /\r\n")]
    [InlineData("User-agent: BadBot\rDisallow: /\r")]
    public void Parse_CarriageReturnLineEndings_SplitsLines(string content)
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse(content);

        // Assert
        Assert.Equal("User-agent: BadBot\nDisallow: /\n", builder.Build());
    }

    [Fact]
    public void Parse_SitemapBetweenUserAgents_KeepsThemInOneGroup()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse("User-agent: BotA\nSitemap: https://localhost/sitemap.xml\nUser-agent: BotB\nDisallow: /\n");

        // Assert
        Assert.Equal(
            "User-agent: BotA\nDisallow: /\n\nUser-agent: BotB\nDisallow: /\n\nSitemap: https://localhost/sitemap.xml\n",
            builder.Build());
    }

    [Fact]
    public void Values_WithLineBreak_Throw()
    {
        var builder = new RobotsBuilder();
        var group = builder.ForAllUserAgents();

        Assert.Throws<ArgumentException>(() => builder.ForUserAgent("BotA\nDisallow: /"));
        Assert.Throws<ArgumentException>(() => builder.AddSitemap("https://localhost/a.xml\r\nUser-agent: BotB"));
        Assert.Throws<ArgumentException>(() => builder.AddComment("comment\nDisallow: /"));
        Assert.Throws<ArgumentException>(() => group.Disallow("/a\nUser-agent: BotB"));
        Assert.Throws<ArgumentException>(() => group.AddComment("comment\nDisallow: /"));
        Assert.Equal("User-agent: *\n", builder.Build());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n  ")]
    public void Parse_EmptyContent_AddsNothing(string content)
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.Parse(content);

        // Assert
        Assert.Empty(builder.Groups);
        Assert.Equal(string.Empty, builder.Build());
    }

    [Fact]
    public void ForUserAgent_EmptyGroup_WritesUserAgentOnly()
    {
        // Arrange
        var builder = new RobotsBuilder();

        // Act
        builder.ForAllUserAgents();

        // Assert
        Assert.Equal("User-agent: *\n", builder.Build());
    }
}
