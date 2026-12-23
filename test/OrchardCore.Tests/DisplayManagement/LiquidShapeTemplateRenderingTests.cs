using OrchardCore.DisplayManagement;
using OrchardCore.Templates.Models;
using OrchardCore.Templates.Services;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Localization;
using OrchardCore.Title.ViewModels;

namespace OrchardCore.Tests.DisplayManagement;

/// <summary>
/// Renders the pages of a tenant whose theme, 'TheBlogTheme', renders its shapes with Liquid templates.
/// </summary>
public class LiquidShapeTemplateRenderingTests
{
    // The localization context of a Liquid shape template is derived from its path.
    private const string BlogPostSummaryContext = "TheBlogTheme.Views.Content-BlogPost.Summary";

    [Fact]
    public async Task BlogHomePage_LiquidShapeTemplates_RenderNestedShapesAndLocalizeWithTheirTemplatePath()
    {
        // Arrange
        using var context = new SiteContext();
        await context.InitializeAsync();
        await TenantLocalizationTestHelper.EnableLocalizationAsync(context, ["en", "fr"]);
        await TenantLocalizationTestHelper.WritePoFileAsync(context, "fr", (BlogPostSummaryContext, "Posted by", "Publié par"));

        // Act. The home page of the tenant, relative to its URL prefix.
        var english = await TenantLocalizationTestHelper.GetPageAsync(context, string.Empty, "en");
        var french = await TenantLocalizationTestHelper.GetPageAsync(context, string.Empty, "fr");

        // Assert. The summary of the blog post (Content-BlogPost.Summary.liquid) is rendered in the list of
        // the blog (Blog-ListPart.liquid) displayed in the layout (Layout.liquid), its link by the 'a' tag.
        var title = english.QuerySelector(".post-preview a .post-title");
        Assert.NotNull(title);
        Assert.False(string.IsNullOrWhiteSpace(title.TextContent));
        Assert.Contains("Posted by", english.QuerySelector(".post-preview .post-meta").TextContent);
        Assert.Contains("Publié par", french.QuerySelector(".post-preview .post-meta").TextContent);
    }

    [Fact]
    public async Task RenderAsync_LiquidWrappers_RenderTheirChildContentAroundTheShape()
    {
        // Arrange
        using var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var templatesManager = scope.ServiceProvider.GetRequiredService<TemplatesManager>();

            await templatesManager.UpdateTemplateAsync("TestTitle", new Template { Content = "{{ Model.Title }}" });
            await templatesManager.UpdateTemplateAsync("TestInner", new Template { Content = "<b title=\"{{ Model.Title }}\">{{ Model.Metadata.ChildContent }}</b>" });
            await templatesManager.UpdateTemplateAsync("TestOuter", new Template { Content = "{% if Model.Metadata.ChildContent %}<p>{{ Model.Metadata.ChildContent }}</p>{% endif %}" });
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var renderer = scope.ServiceProvider.GetRequiredService<IShapeRenderer>();
            var shape = new Shape("TestTitle", new TitlePartViewModel { Title = "<Title>" }) { Wrappers = ["TestInner", "TestOuter"] };

            // Act
            var html = await renderer.RenderToStringAsync(shape);

            // Assert
            Assert.Equal("<p><b title=\"&lt;Title&gt;\">&lt;Title&gt;</b></p>", html);
        });
    }
}
