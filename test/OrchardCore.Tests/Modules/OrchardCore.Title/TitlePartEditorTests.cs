using AngleSharp.Html.Parser;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Modules.OrchardCore.Title;

public class TitlePartEditorTests
{
    [Fact]
    public async Task Edit_PartNotRenamed_LabelsTheInputTitle()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        Assert.Equal("Title", await GetTitleLabelAsync(context));
    }

    [Fact]
    public async Task Edit_DefaultNameStoredOnContentType_LabelsTheInputTitle()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        // Saving the settings of the part in the content type editor stores its current display name.
        await AlterArticleTitlePartAsync(context, typePartDisplayName: "Title", partDisplayName: null);

        Assert.Equal("Title", await GetTitleLabelAsync(context));
    }

    [Fact]
    public async Task Edit_RenamedOnContentPart_LabelsTheInputWithTheDisplayName()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await AlterArticleTitlePartAsync(context, typePartDisplayName: "Title", partDisplayName: "Subject");

        Assert.Equal("Subject", await GetTitleLabelAsync(context));
    }

    [Fact]
    public async Task Edit_RenamedOnContentType_LabelsTheInputWithTheContentTypeDisplayName()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await AlterArticleTitlePartAsync(context, typePartDisplayName: "Headline <b>", partDisplayName: "Subject");

        // The name is encoded in the page, so the parsed label holds it as text.
        Assert.Equal("Headline <b>", await GetTitleLabelAsync(context));
    }

    [Fact]
    public async Task Edit_WhitespaceDisplayNames_LabelsTheInputTitle()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await AlterArticleTitlePartAsync(context, typePartDisplayName: "   ", partDisplayName: " ");

        Assert.Equal("Title", await GetTitleLabelAsync(context));
    }

    private static Task AlterArticleTitlePartAsync(SiteContext context, string typePartDisplayName, string partDisplayName)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var contentDefinitionManager = scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>();

            await contentDefinitionManager.AlterPartDefinitionAsync("TitlePart", part => part.WithDisplayName(partDisplayName));

            await contentDefinitionManager.AlterTypeDefinitionAsync("Article", type => type
                .WithPart("TitlePart", part => part.WithDisplayName(typePartDisplayName)));
        });

    private static async Task<string> GetTitleLabelAsync(SiteContext context)
    {
        var response = await context.Client.GetAsync("Admin/Contents/ContentTypes/Article/Create", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        using var document = new HtmlParser().ParseDocument(html);

        return Assert.Single(document.QuerySelectorAll("label[for='TitlePart_Title']")).TextContent.Trim();
    }
}
