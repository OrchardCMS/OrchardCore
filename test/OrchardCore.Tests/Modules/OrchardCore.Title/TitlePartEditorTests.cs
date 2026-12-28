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

        // A content type can store a copy of the default name of the part.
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

    [Fact]
    public async Task Edit_RenamedAfterSavingTheContentTypeSettings_LabelsTheInputWithTheLastDisplayName()
    {
        using var context = new SiteContext();
        await context.InitializeAsync();

        await RenameTitlePartAsync(context, "Subject");
        await SaveArticleTitlePartSettingsAsync(context);
        await RenameTitlePartAsync(context, "Headline");

        Assert.Equal("Headline", await GetTitleLabelAsync(context));
    }

    private static Task RenameTitlePartAsync(SiteContext context, string displayName)
        => context.UsingTenantScopeAsync(scope => scope.ServiceProvider.GetRequiredService<IContentDefinitionManager>()
            .AlterPartDefinitionAsync("TitlePart", part => part.WithDisplayName(displayName)));

    // Saves the settings of the part in the content type editor, with the antiforgery token of its page.
    private static async Task SaveArticleTitlePartSettingsAsync(SiteContext context)
    {
        const string url = "Admin/ContentTypes/Article/ContentParts/TitlePart/Edit";

        using var page = await context.Client.GetAsync(url, TestContext.Current.CancellationToken);
        page.EnsureSuccessStatusCode();

        using var document = new HtmlParser().ParseDocument(await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = document.QuerySelector("input[name=__RequestVerificationToken]").GetAttribute("value"),
                ["submit.Save"] = "Save",
            }),
        };
        request.Headers.Add("Cookie", string.Join("; ", page.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0])));

        using var response = await context.Client.SendAsync(request, TestContext.Current.CancellationToken);

        // The editor redirects to the content type once the settings are saved.
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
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
