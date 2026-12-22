using Microsoft.Playwright;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

// Covers OrchardCore.Features' features-index.ts, the interactive admin script of the
// features page (search/filter, keyboard Escape handling, the switches and the details
// of a feature) converted from onDocumentReady/jQuery in PR #19522. This exact class of bug
// already shipped once and was only caught manually (commit f5533d29bd on that PR): three
// independent attribute/value mismatches between features-index.ts and Features.cshtml
// (data-search-text vs. the real data-filter-value, wrong status-filter option values, a
// visibility-filter checkbox .value collision) together made the page render as
// permanently empty regardless of filter state.
public sealed class FeaturesIndexTests : CmsTestBase<BlogFixture>, IClassFixture<BlogFixture>
{
    public FeaturesIndexTests(BlogFixture fixture) : base(fixture) { }

    [Fact]
    public async Task Search_PartialModuleName_FiltersToMatchingFeaturesOnly()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/Features");

        var allFeatureItems = page.Locator(".list-group-item[data-filter-value]");
        var visibleItems = allFeatureItems.Locator("visible=true");

        // The visibility filter defaults to hiding on-demand and always-enabled features,
        // so "visible by default" is a strict subset of "all items" - capture the actual
        // default-visible count rather than assuming every item starts visible.
        var visibleCountBeforeFilter = await visibleItems.CountAsync();
        Assert.True(visibleCountBeforeFilter > 1, "Expected more than one visible feature item on a stock CMS setup.");

        var searchBox = page.Locator("#search-box");
        await searchBox.FillAsync("Markdown");

        // The regression this guards against made EVERY item disappear regardless of
        // filter text, so asserting "some but not all" items remain visible is the
        // meaningful check, not just ">= 1".
        await Assertions.Expect(visibleItems).Not.ToHaveCountAsync(0);
        await Assertions.Expect(visibleItems).Not.ToHaveCountAsync(visibleCountBeforeFilter);

        // The Markdown feature/module must be among the still-visible items.
        await Assertions.Expect(visibleItems.Filter(new LocatorFilterOptions { HasText = "Markdown" }))
            .Not.ToHaveCountAsync(0);

        await searchBox.FillAsync(string.Empty);
        await Assertions.Expect(visibleItems).ToHaveCountAsync(visibleCountBeforeFilter);

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task SearchBox_EscapeKey_ClearsFilterAndRestoresAllFeatures()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/Features");

        var allFeatureItems = page.Locator(".list-group-item[data-filter-value]");
        var visibleItems = allFeatureItems.Locator("visible=true");
        var visibleCountBeforeFilter = await visibleItems.CountAsync();

        var searchBox = page.Locator("#search-box");
        await searchBox.FillAsync("Markdown");
        await Assertions.Expect(visibleItems).Not.ToHaveCountAsync(visibleCountBeforeFilter);

        await searchBox.PressAsync("Escape");

        await Assertions.Expect(searchBox).ToHaveValueAsync(string.Empty);
        await Assertions.Expect(visibleItems).ToHaveCountAsync(visibleCountBeforeFilter);

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task Toggle_FeatureWithDisabledDependency_TurnsOnDependencyUntilDiscarded()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/Features");

        var swaggerToggle = page.FeatureToggle("OrchardCore.OpenApi.SwaggerUI");
        var openApiToggle = page.FeatureToggle("OrchardCore.OpenApi");
        var openApiRow = page.Locator(".list-group-item[data-feature-id='OrchardCore.OpenApi']");
        var save = page.Locator("#features-save");

        await Assertions.Expect(swaggerToggle).Not.ToBeCheckedAsync();
        await Assertions.Expect(openApiToggle).Not.ToBeCheckedAsync();
        await Assertions.Expect(save).ToBeDisabledAsync();

        // Turning on a feature turns on the features it depends on, which the save enables with it.
        await swaggerToggle.CheckAsync();

        await Assertions.Expect(openApiToggle).ToBeCheckedAsync();
        await Assertions.Expect(openApiRow.Locator(".feature-pending")).ToHaveTextAsync("Enabled with OpenApi Swagger UI");
        await Assertions.Expect(page.Locator("#features-pending-summary")).ToHaveTextAsync("2 changes to apply");
        await Assertions.Expect(save).ToHaveTextAsync("Apply");
        await Assertions.Expect(save).ToBeEnabledAsync();
        await Assertions.Expect(page.Locator("#features-changes input[name='EnableIds']")).ToHaveCountAsync(1);

        // The dependency follows the feature depending on it: its switch is locked until that change is undone.
        await Assertions.Expect(openApiToggle).ToBeDisabledAsync();

        await swaggerToggle.UncheckAsync();

        await Assertions.Expect(openApiToggle).Not.ToBeCheckedAsync();
        await Assertions.Expect(openApiToggle).ToBeEnabledAsync();
        await Assertions.Expect(save).ToBeDisabledAsync();

        await swaggerToggle.CheckAsync();
        await page.Locator("#features-discard").ClickAsync();

        await Assertions.Expect(swaggerToggle).Not.ToBeCheckedAsync();
        await Assertions.Expect(openApiToggle).Not.ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#features-changes input")).ToHaveCountAsync(0);

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task CategorySwitch_TurnedOn_TurnsOnItsFeaturesAndIgnoresLaterChanges()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/Features");

        var group = page.Locator(".feature-group").Filter(new LocatorFilterOptions { Has = page.Locator(".feature-group-title", new() { HasTextRegex = new System.Text.RegularExpressions.Regex("^Api$") }) });
        var groupSwitch = group.Locator(".feature-group-switch");
        var featureSwitches = group.Locator(".feature-switch:not([disabled])");

        await Assertions.Expect(groupSwitch).Not.ToBeCheckedAsync();

        // The switch of the category turns on every feature of the category that can be turned.
        await groupSwitch.CheckAsync();

        var count = await featureSwitches.CountAsync();
        Assert.True(count > 1);

        for (var i = 0; i < count; i++)
        {
            await Assertions.Expect(featureSwitches.Nth(i)).ToBeCheckedAsync();
        }

        // Turning one feature off doesn't change the switch of the category.
        await page.FeatureToggle("OrchardCore.Apis.GraphQL").UncheckAsync();
        await Assertions.Expect(groupSwitch).ToBeCheckedAsync();

        await groupSwitch.UncheckAsync();

        for (var i = 0; i < count; i++)
        {
            await Assertions.Expect(featureSwitches.Nth(i)).Not.ToBeCheckedAsync();
        }

        await Assertions.Expect(page.Locator("#features-save")).ToBeDisabledAsync();

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task FeatureName_Click_ShowsDetailsWithIdAndDependencies()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/Features");

        // The list doesn't show the ids or the dependencies of the features, only their details do.
        await Assertions.Expect(page.Locator(".feature-group code")).ToHaveCountAsync(0);

        await page.Locator(".feature-details-button[data-feature-id='OrchardCore.OpenApi.SwaggerUI']").ClickAsync();

        var details = page.Locator("#feature-details");
        await Assertions.Expect(details).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("#feature-details-title")).ToHaveTextAsync("OpenApi Swagger UI");
        await Assertions.Expect(details.Locator(".feature-details-info code").First).ToHaveTextAsync("OrchardCore.OpenApi.SwaggerUI");

        // A dependency named in the details opens in their place.
        await details.Locator(".feature-details-link[data-feature-id='OrchardCore.OpenApi']").ClickAsync();
        await Assertions.Expect(page.Locator("#feature-details-title")).ToHaveTextAsync("OpenApi");

        await details.Locator(".feature-details-close").ClickAsync();
        await Assertions.Expect(details).Not.ToBeVisibleAsync();

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }
}
