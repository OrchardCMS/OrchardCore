using Microsoft.Playwright;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

// Covers the browser validation of the admin forms with tabs: the browser can't focus an invalid field of a hidden tab,
// so the admin themes show its tab first (invalidFields.ts). Uses the PartToggleEditorTests recipe for its ToggleContainer
// content type, whose BagPart items have tabs of their own.
public sealed class AdminTabsTests : CmsTestBase<PartToggleEditorTestsFixture>, IClassFixture<PartToggleEditorTestsFixture>
{
    public AdminTabsTests(PartToggleEditorTestsFixture fixture) : base(fixture) { }

    [Fact]
    public async Task Save_InvalidFieldInHiddenTab_ShowsItsTab()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        await page.GotoAndAssertOkAsync("/Admin/Settings/general");

        var cdnBaseUrl = page.Locator("#ISite_CdnBaseUrl");

        await Tab(page, "Resources").ClickAsync();
        await cdnBaseUrl.FillAsync("/cdn");
        await Tab(page, "Site").ClickAsync();
        await Assertions.Expect(cdnBaseUrl).ToBeHiddenAsync();

        await page.ClickSaveAsync();
        await Assertions.Expect(cdnBaseUrl).ToBeVisibleAsync();
        await Assertions.Expect(cdnBaseUrl).ToBeFocusedAsync();

        // The form is saved once the field is valid.
        await cdnBaseUrl.ClearAsync();
        await page.ClickSaveAsync();
        await Assertions.Expect(page.Locator(".message-success")).ToBeVisibleAsync();

        await page.CloseAsync();
    }

    [Fact]
    public async Task Save_InvalidFieldsInSeveralTabs_ShowsTheTabOfTheFirstOne()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        await page.GotoAndAssertOkAsync("/Admin/Settings/general");

        var baseUrl = page.Locator("#ISite_BaseUrl");

        await baseUrl.FillAsync("/site");
        await Tab(page, "Resources").ClickAsync();
        await page.Locator("#ISite_CdnBaseUrl").FillAsync("/cdn");
        await Assertions.Expect(baseUrl).ToBeHiddenAsync();

        await page.ClickSaveAsync();
        await Assertions.Expect(baseUrl).ToBeVisibleAsync();
        await Assertions.Expect(baseUrl).ToBeFocusedAsync();

        await page.CloseAsync();
    }

    [Fact]
    public async Task Publish_InvalidFieldInNestedTabOfCollapsedItem_ShowsItsTabs()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentTypes/ToggleContainer/Create");

        await page.Locator(".add-widget[data-widget-type='ToggleItem']").ClickAsync();

        var item = page.Locator(".widget-template-placeholder-bagpart .widget-editor[data-content-type='ToggleItem']");
        var latitude = item.Locator("input[name$='.Latitude']");

        // Hide the field in a tab of the item, which is collapsed in a hidden tab of the container.
        await latitude.FillAsync("100");
        await Tab(item, "SEO").ClickAsync();
        await item.Locator(".widget-editor-btn-collapse").ClickAsync();
        await Tab(page, "SEO").First.ClickAsync();
        await Assertions.Expect(item).ToBeHiddenAsync();

        await page.ClickPublishAsync();
        await Assertions.Expect(latitude).ToBeVisibleAsync();
        await Assertions.Expect(latitude).ToBeFocusedAsync();

        await page.CloseAsync();
    }

    [Fact]
    public async Task Save_InvalidFieldInHiddenTabOfTheOldAdmin_ShowsItsTab()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        await SetAdminThemeAsync(page, "TheOldAdmin");

        try
        {
            await page.GotoAndAssertOkAsync("/Admin/Settings/general");
            await Assertions.Expect(page.Locator("script[src*='/TheOldAdmin/js/theoldadmin/']")).ToHaveCountAsync(1);

            var cdnBaseUrl = page.Locator("#ISite_CdnBaseUrl");

            await Tab(page, "Resources").ClickAsync();
            await cdnBaseUrl.FillAsync("/cdn");
            await Tab(page, "Site").ClickAsync();
            await Assertions.Expect(cdnBaseUrl).ToBeHiddenAsync();

            await page.ClickSaveAsync();
            await Assertions.Expect(cdnBaseUrl).ToBeVisibleAsync();
            await Assertions.Expect(cdnBaseUrl).ToBeFocusedAsync();
        }
        finally
        {
            await SetAdminThemeAsync(page, "TheAdmin");
            await page.CloseAsync();
        }
    }

    private static async Task SetAdminThemeAsync(IPage page, string theme)
    {
        await page.GotoAndAssertOkAsync("/Admin/Themes");
        await page.Locator($"form[action*='SetCurrentTheme/{theme}'] button").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private static ILocator Tab(IPage page, string name)
        => page.GetByRole(AriaRole.Tab, new() { Name = name, Exact = true });

    private static ILocator Tab(ILocator container, string name)
        => container.GetByRole(AriaRole.Tab, new() { Name = name, Exact = true });
}
