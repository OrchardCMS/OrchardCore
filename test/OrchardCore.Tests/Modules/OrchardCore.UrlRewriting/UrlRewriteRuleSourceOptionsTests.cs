using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.UrlRewriting;
using OrchardCore.UrlRewriting.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.UrlRewriting;

public class UrlRewriteRuleSourceOptionsTests
{
    [Theory]
    [InlineData(UrlRedirectRuleSource.SourceName, "Redirect", "URL redirect rule", typeof(UrlRedirectRuleSource))]
    [InlineData(UrlRewriteRuleSource.SourceName, "Rewrite", "URL rewrite rule", typeof(UrlRewriteRuleSource))]
    public void AddRewriteRuleSource_BuiltInSource_DescribesItWithItsStaticMembers(string name, string displayName, string description, Type sourceType)
    {
        // Arrange
        var services = new ServiceCollection()
            .AddOptions()
            .AddRewriteRuleSource<UrlRedirectRuleSource>(UrlRedirectRuleSource.SourceName)
            .AddRewriteRuleSource<UrlRewriteRuleSource>(UrlRewriteRuleSource.SourceName)
            .BuildServiceProvider();

        // Act
        var options = services.GetRequiredService<IOptions<UrlRewriteRuleSourceOptions>>().Value;

        // Assert
        var descriptor = Assert.Contains(name, options.Sources);
        Assert.Equal(displayName, descriptor.DisplayName.Value);
        Assert.Equal(sourceType, descriptor.DisplayName.Type);
        Assert.Equal(description, descriptor.Description.Value);
        Assert.Equal(sourceType, descriptor.Description.Type);
    }

    [Theory]
    [InlineData(UrlRedirectRuleSource.SourceName, typeof(UrlRedirectRuleSource))]
    [InlineData(UrlRewriteRuleSource.SourceName, typeof(UrlRewriteRuleSource))]
    public void GetKeyedRewriteRuleSource_RegisteredSource_ReturnsTheSource(string name, Type sourceType)
    {
        // Arrange
        var services = new ServiceCollection()
            .AddOptions()
            .AddRewriteRuleSource<UrlRedirectRuleSource>(UrlRedirectRuleSource.SourceName)
            .AddRewriteRuleSource<UrlRewriteRuleSource>(UrlRewriteRuleSource.SourceName)
            .BuildServiceProvider();

        // Act
        var source = services.GetKeyedRewriteRuleSource(name);

        // Assert
        Assert.IsType(sourceType, source);
        Assert.Same(services.GetRequiredService(sourceType), source);
    }

    [Fact]
    public void GetKeyedRewriteRuleSource_UnknownSource_ReturnsNull()
    {
        // Arrange
        var services = new ServiceCollection()
            .AddOptions()
            .AddRewriteRuleSource<UrlRedirectRuleSource>(UrlRedirectRuleSource.SourceName)
            .BuildServiceProvider();

        // Act & Assert
        Assert.Null(services.GetKeyedRewriteRuleSource("Missing"));
    }

    [Fact]
    public void AddRewriteRuleSource_SameNameTwice_DescribesTheResolvedSource()
    {
        // Arrange
        var services = new ServiceCollection()
            .AddOptions()
            .AddRewriteRuleSource<UrlRedirectRuleSource>("Shared")
            .AddRewriteRuleSource<UrlRewriteRuleSource>("Shared")
            .BuildServiceProvider();

        // Act
        var source = services.GetKeyedRewriteRuleSource("Shared");
        var options = services.GetRequiredService<IOptions<UrlRewriteRuleSourceOptions>>().Value;

        // Assert
        Assert.IsType<UrlRewriteRuleSource>(source);
        Assert.Same(UrlRewriteRuleSource.DisplayName, options.Sources["Shared"].DisplayName);
        Assert.Same(UrlRewriteRuleSource.Description, options.Sources["Shared"].Description);
    }
}
