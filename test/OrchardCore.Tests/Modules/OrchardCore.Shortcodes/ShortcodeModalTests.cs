using System.Text.Json.Nodes;
using AngleSharp.Html.Parser;
using OrchardCore.Shortcodes;
using OrchardCore.Shortcodes.Models;
using OrchardCore.Shortcodes.Services;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Shortcodes;

public class ShortcodeModalTests
{
    [Fact]
    public async Task Render_ShortcodeWithoutCategories_SerializesEmptyCategories()
    {
        using var context = new SiteContext();

        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            // Describes this tenant's own 'locale' shortcode the way a module registering one without categories does.
            var options = scope.ServiceProvider.GetRequiredService<IOptions<ShortcodeOptions>>().Value;
            options.Shortcodes["locale"].Categories = null;

            var templatesManager = scope.ServiceProvider.GetRequiredService<ShortcodeTemplatesManager>();
            await templatesManager.UpdateShortcodeTemplateAsync("null-categories", new ShortcodeTemplate
            {
                Content = "Null categories",
                Categories = null,
            });
        });

        using var response = await context.Client.GetAsync("Admin/Contents/ContentTypes/Article/Create", TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = new HtmlParser().ParseDocument(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var modal = Assert.Single(document.QuerySelectorAll("#shortcodeModal"));
        var shortcodes = JsonNode.Parse(modal.GetAttribute("data-shortcodes")).AsArray()
            .ToDictionary(shortcode => shortcode["name"].GetValue<string>(), shortcode => shortcode["categories"]);

        // The picker filters with 'categories.some(...)', so every shortcode needs an array, also an uncategorized one.
        Assert.All(shortcodes.Values, categories => Assert.IsType<JsonArray>(categories));
        Assert.Empty(shortcodes["locale"].AsArray());
        Assert.Empty(shortcodes["null-categories"].AsArray());
        Assert.Equal(["HTML Content", "Media"], shortcodes["image"].AsArray().Select(category => category.GetValue<string>()));
        Assert.DoesNotContain("Localization", JsonNode.Parse(modal.GetAttribute("data-categories")).AsArray().Select(category => category.GetValue<string>()));
    }
}
