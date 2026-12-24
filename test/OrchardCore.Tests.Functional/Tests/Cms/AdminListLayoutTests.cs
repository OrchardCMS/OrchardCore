using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using OrchardCore.Admin;
using OrchardCore.Admin.Models;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

// Exercises view-defined lists, provider overrides, layout preferences and persisted contained-item ordering.
public sealed class AdminListLayoutTests : CmsTestBase<AdminListLayoutTestsFixture>, IClassFixture<AdminListLayoutTestsFixture>
{
    // The lists of the features the Blog recipe enables, and of the Assisted Templates and Shape Tracing features, enabled by the test.
    private static readonly string[] _lists =
    [
        "/Admin/Users/Index",
        "/Admin/Roles/Index",
        "/Admin/ContentTypes/List",
        "/Admin/ContentTypes/ListParts",
        "/Admin/Contents/ContentItems",
        "/Admin/AdminMenu/List",
        "/Admin/DeploymentPlan/Index",
        "/Admin/Deployment/RemoteInstance/Index",
        "/Admin/Deployment/RemoteClient/Index",
        "/Admin/indexing",
        "/Admin/Jobs",
        "/Admin/Jobs/Runs",
        "/Admin/Jobs/Schedules",
        "/Admin/Layers",
        "/Admin/MediaProfiles",
        "/Admin/Placements",
        "/Admin/Queries/Index",
        "/Admin/Recipes",
        "/Admin/Shortcodes",
        "/Admin/Templates",
        "/Admin/TemplateSources/Theme",
        "/Admin/TemplateSources/Theme?Options.AdminTemplates=true",
        "/Admin/TemplateSources/Feature",
        "/Admin/TemplateSources/Feature?Options.AdminTemplates=true",
        "/Admin/TemplateSources/Theme/Alternates?name=Content",
        "/Admin/Features",
        "/Admin/TheAdmin/Schemes",
    ];

    public AdminListLayoutTests(AdminListLayoutTestsFixture fixture) : base(fixture) { }

    [Theory]
    [InlineData("List", "Buttons")]
    [InlineData("Grid", "Menu")]
    public async Task Grouping_FilteredContent_FillsPagesRepeatsHeadersAndRemembersChoice(string layout, string actionsLayout)
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();
        await page.SetAdminListSettingsAsync(layout, allowUserSelection: true, actionsLayout);
        await page.GotoAndAssertOkAsync("/Admin/Settings/general");
        await page.GetByLabel("Page size", new() { Exact = true }).FillAsync("5");
        await page.ClickSaveAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var prefix = $"Grouping{layout}";
        foreach (var type in new[] { "Article", "Page" })
        {
            for (var i = 0; i < 3; i++)
            {
                await page.GotoAndAssertOkAsync($"/Admin/Contents/ContentTypes/{type}/Create");
                await page.Locator("#TitlePart_Title").FillAsync($"{prefix} {type} {i}");
                await page.ClickPublishAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }
        }

        var url = $"/Admin/Contents/ContentItems?q={prefix}%20sort:Title&groupBy=ContentType&pageSize=5&layout={layout}";
        await page.GotoAndAssertOkAsync(url);
        var rows = page.Locator("[data-admin-list-group]");
        var headers = page.Locator("[data-admin-list-group-header]");
        await Assertions.Expect(rows).ToHaveCountAsync(5);
        await Assertions.Expect(headers).ToHaveCountAsync(2);
        Assert.Equal(0, await headers.Locator("input[type='checkbox']").CountAsync());

        // The items keep the selected sort within their group.
        string[] titles = [$"{prefix} Article 0", $"{prefix} Article 1", $"{prefix} Article 2", $"{prefix} Page 0", $"{prefix} Page 1"];
        await Assertions.Expect(rows).ToContainTextAsync(titles);
        var continuedKey = await headers.Last.GetAttributeAsync("data-admin-list-group-header");

        await page.Locator("a[href*='pagenum=2']").Last.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Equal("ContentType", QueryHelpers.ParseQuery(new Uri(page.Url).Query)["groupBy"]);
        await Assertions.Expect(rows).ToHaveCountAsync(1);
        await Assertions.Expect(headers).ToHaveCountAsync(1);
        Assert.Equal(continuedKey, await headers.First.GetAttributeAsync("data-admin-list-group-header"));

        await page.GotoAndAssertOkAsync($"/Admin/Contents/ContentItems?q={prefix}%20sort:Title&pageSize=5&layout={layout}");
        await Assertions.Expect(rows).ToHaveCountAsync(5);
        await Assertions.Expect(headers).ToHaveCountAsync(2);
        await page.Locator(".admin-list-grouping-selector button").ClickAsync();
        await page.Locator(".admin-list-grouping-selector a", new() { HasText = "None" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Contains("groupBy=None", page.Url);
        Assert.Contains(prefix, QueryHelpers.ParseQuery(new Uri(page.Url).Query)["q"].ToString());
        await Assertions.Expect(headers).ToHaveCountAsync(0);

        await page.GotoAndAssertOkAsync($"/Admin/ContentTypes/List?groupBy=Category&layout={layout}");
        await Assertions.Expect(headers.First).ToBeVisibleAsync();
        await page.Locator("#search-box").FillAsync("no-matching-grouped-content-type");
        await Assertions.Expect(page.Locator("[data-admin-list-group-header]:visible")).ToHaveCountAsync(0);
        await page.Locator("#search-box").FillAsync("Article");
        await Assertions.Expect(page.Locator("[data-admin-list-group-header]:visible")).ToHaveCountAsync(1);
        await page.SetViewportSizeAsync(390, 844);
        await page.WaitForFunctionAsync("document.documentElement.scrollWidth <= window.innerWidth");

        await page.SetViewportSizeAsync(1280, 800);
        await page.GotoAndAssertOkAsync("/Admin/Settings/general");
        await page.GetByLabel("Page size", new() { Exact = true }).FillAsync("10");
        await page.ClickSaveAsync();
        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Theory]
    [InlineData("List")]
    [InlineData("Grid")]
    public async Task ActionsLayout_SplitButton_OpensEditDirectlyAndKeepsOtherActionsInMenu(string layout)
    {
        var page = await Fixture.CreatePageAsync();
        await page.SetViewportSizeAsync(1280, 800);
        await page.LoginAsync();
        await page.SetAdminListSettingsAsync(layout, allowUserSelection: false, actionsLayout: "SplitButton");
        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentTypes/Article/Create");
        var title = $"Split button {layout} article";
        await page.Locator("#TitlePart_Title").FillAsync(title);
        await page.ClickPublishAsync();

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentItems");
        var row = page.Locator(".admin-list-grid-row, ul.admin-list-list > li.list-group-item").Filter(new() { HasText = title });
        var splitButton = row.Locator(".admin-list-actions-split-button");
        var edit = splitButton.GetByRole(AriaRole.Link, new() { Name = "Edit", Exact = true });
        var toggle = splitButton.GetByRole(AriaRole.Button, new() { Name = "Actions", Exact = true });
        var view = splitButton.Locator(".dropdown-menu a.view");

        await Assertions.Expect(edit).ToBeVisibleAsync();
        await Assertions.Expect(view).ToBeHiddenAsync();
        await toggle.ClickAsync();
        await Assertions.Expect(view).ToBeVisibleAsync();
        await Assertions.Expect(splitButton.Locator(".dropdown-menu a.edit")).ToHaveCountAsync(0);
        await edit.ClickAsync();
        await Assertions.Expect(page.Locator("#TitlePart_Title")).ToHaveValueAsync(title);

        var footer = page.Locator(".action-bar-bottom");
        var moreActions = footer.GetByRole(AriaRole.Button, new() { Name = "More actions", Exact = true });
        var delete = footer.Locator(".action-bar-menu-items .btn-danger").Filter(new() { HasText = "Delete" });

        await Assertions.Expect(footer.Locator(".btn.publish")).ToBeVisibleAsync();
        await Assertions.Expect(delete).ToBeHiddenAsync();
        await moreActions.ClickAsync();
        await Assertions.Expect(delete).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ActionsLayout_Menu_LocalizationsSubmenuCreatesAndEditsTranslations()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.EnableFeatureAsync(string.Empty, "OrchardCore.ContentLocalization");
        await page.GotoAndAssertOkAsync("/Admin/Settings/localization");
        await page.Locator(".localization-settings-wrapper input[name$='SupportedCultures']").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.Locator(".localization-settings-wrapper").EvaluateAsync(
            """
            element => {
                element.querySelector('input[name$="SupportedCultures"]').value = JSON.stringify(['en-US', 'fr-FR', 'de-DE']);
                element.querySelector('input[name$="DefaultCulture"]').value = 'en-US';
            }
            """);
        await page.ClickSaveAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.GotoAndAssertOkAsync("/Admin/ContentTypes/AddPartsTo/Article");
        var part = page.Locator("li.list-group-item").Filter(new() { Has = page.Locator("input[value='LocalizationPart']") });
        await part.Locator("input[type='checkbox']").CheckAsync();
        await page.ClickSaveAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentTypes/Article/Create");
        await page.Locator("#TitlePart_Title").FillAsync("Menu localization article");
        await page.ClickPublishAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        foreach (var layout in new[] { "List", "Grid" })
        {
            await page.SetAdminListSettingsAsync(layout, allowUserSelection: false, actionsLayout: "Menu");
            var actionsSetting = page.GetByLabel("Actions layout", new() { Exact = true });
            await Assertions.Expect(actionsSetting.Locator("xpath=ancestor::fieldset[1]/legend")).ToHaveTextAsync("Appearance");

            await page.GotoAndAssertOkAsync("/Admin/Contents/ContentItems");
            var row = page.Locator(".admin-list-grid-row, ul.admin-list-list > li.list-group-item")
                .Filter(new() { HasText = "Menu localization article" });
            var actions = row.Locator(".admin-list-actions-menu");
            var toggle = actions.Locator(":scope > button");
            var localizations = actions.Locator("button.localizations");
            var createFrench = actions.Locator("a[title='Create French (France)']");
            var editFrench = actions.Locator("a[title='Edit French (France)']");

            await toggle.ClickAsync();
            await localizations.ClickAsync();
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
            await Assertions.Expect(actions.Locator("a[title='Create German (Germany)']")).ToBeVisibleAsync();

            await localizations.ClickAsync();
            await Assertions.Expect(localizations).ToHaveAttributeAsync("aria-expanded", "false");
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");

            await localizations.PressAsync("ArrowDown");
            await Assertions.Expect(actions.Locator(".localizations + .dropdown-menu a").First).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(localizations).ToBeFocusedAsync();
            await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");

            await localizations.ClickAsync();
            await toggle.ClickAsync();
            await Assertions.Expect(localizations).ToHaveAttributeAsync("aria-expanded", "false");
            await toggle.ClickAsync();
            await Assertions.Expect(localizations).ToHaveAttributeAsync("aria-expanded", "false");
            await localizations.ClickAsync();

            if (layout == "List")
            {
                await createFrench.ClickAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await page.Locator("#TitlePart_Title").FillAsync("French localization article");
                await page.ClickPublishAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }
            else
            {
                await editFrench.ClickAsync();
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                await Assertions.Expect(page.Locator("#TitlePart_Title")).ToHaveValueAsync("French localization article");
            }
        }

        await AssertMenuStaysBelowTheTopBarAsync(page);
        await page.SetAdminListSettingsAsync("List", allowUserSelection: false, actionsLayout: "Buttons");
        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentItems");
        await page.Locator(".localizations").First.ClickAsync();
        await Assertions.Expect(page.Locator(".localizations").First).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(page.Locator(".localizations + .dropdown-menu.show a").First).ToBeVisibleAsync();

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    // Expanding the Localizations submenu makes its menu taller. When the taller menu no longer fits below its toggle
    // but still fits above it, as long as it may slide under the fixed top bar, it must stay below: nothing under the
    // top bar can be clicked, and the page cannot scroll to reveal it. The squeeze is measured, not hard coded, so it
    // does not depend on the fonts or the height of the runner.
    private static async Task AssertMenuStaysBelowTheTopBarAsync(IPage page)
    {
        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentItems");
        var row = page.Locator(".admin-list-grid-row, ul.admin-list-list > li.list-group-item")
            .Filter(new() { HasText = "Menu localization article" });
        var actions = row.Locator(".admin-list-actions-menu");
        var toggle = actions.Locator(":scope > button");
        var menu = actions.Locator(":scope > .dropdown-menu");
        var localizations = actions.Locator("button.localizations");
        var originalViewport = page.ViewportSize;

        await toggle.ClickAsync();
        await localizations.ClickAsync();
        var menuBox = await menu.BoundingBoxAsync();
        await toggle.ClickAsync();
        await Assertions.Expect(menu).Not.ToBeVisibleAsync();
        await page.EvaluateAsync("() => window.scrollTo(0, 0)");

        var topBarBox = await page.Locator(".ta-navbar-top").BoundingBoxAsync();
        var toggleBox = await toggle.BoundingBoxAsync();

        // Make the expanded menu fit above the toggle with only half of the top bar to spare: push the toggle down
        // when the menu is too tall for the room above it, and stretch the menu when there is more room than it needs.
        // Then size the viewport so the menu does not fit below the toggle.
        const int popperOffset = 2;
        var spare = topBarBox.Height / 2;
        var shift = Math.Max(0, menuBox.Height + spare + popperOffset - toggleBox.Y);
        var toggleTop = toggleBox.Y + shift;
        var menuHeight = toggleTop - popperOffset - spare;
        await page.AddStyleTagAsync(new()
        {
            Content = FormattableString.Invariant($".admin-list {{ margin-top: {shift}px }} .admin-list-actions-menu > .dropdown-menu {{ min-height: {menuHeight}px }}"),
        });
        await page.SetViewportSizeAsync(originalViewport.Width, (int)(toggleTop + toggleBox.Height + (menuHeight / 2)));

        await toggle.ClickAsync();
        await localizations.ClickAsync();
        await Assertions.Expect(menu).ToHaveAttributeAsync("data-popper-placement", new Regex("^bottom"));

        await localizations.ClickAsync();
        await Assertions.Expect(localizations).ToHaveAttributeAsync("aria-expanded", "false");

        await page.SetViewportSizeAsync(originalViewport.Width, originalViewport.Height);
    }

    [Fact]
    public async Task LayoutSelector_UserPicksGrid_ListRendersViewDefinedColumnsAndKeepsTheChoice()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.SetAdminListSettingsAsync("List", allowUserSelection: true);

        // Asked for explicitly, so the list renders its rows whole whatever layout the other test gave the site.
        await page.GotoAndAssertOkAsync("/Admin/Users/Index?q=admin&page=1&pageSize=1&layout=List");
        await Assertions.Expect(page.Locator("ul.admin-list-list li.list-group-item:not(.text-bg-theme)", new() { HasText = "admin" }).First).ToBeVisibleAsync();

        var selector = page.Locator(".admin-list-layout-selector");
        await Assertions.Expect(selector).ToHaveCountAsync(1);

        await selector.Locator("a[title='Grid']").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.Contains("layout=Grid", page.Url);
        var query = QueryHelpers.ParseQuery(new Uri(page.Url).Query);
        Assert.Equal("admin", query["q"]);
        Assert.Equal("1", query["page"]);
        Assert.Equal("1", query["pageSize"]);
        await Assertions.Expect(page.Locator("input[name='Options.SearchText']")).ToHaveValueAsync("admin");

        // The view declares the headers; cells reuse the shapes returned by the row display drivers.
        Assert.Equal(["", "User", "Roles", "Actions"], await HeadersAsync(page));
        await Assertions.Expect(page.Locator(".admin-list-grid .admin-list-grid-row .admin-list-column-user", new() { HasText = "admin" }).First).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("label#items")).ToHaveTextAsync(new Regex("^1 item"));

        // The choice is kept for the list, so it opens the same way without the query string.
        await page.GotoAndAssertOkAsync("/Admin/Users/Index");
        await Assertions.Expect(page.Locator(".admin-list-grid")).ToHaveCountAsync(1);

        await page.Locator(".admin-list-layout-selector a[title='List']").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.GotoAndAssertOkAsync("/Admin/Users/Index");
        await Assertions.Expect(page.Locator(".admin-list-list")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator(".admin-list-grid")).ToHaveCountAsync(0);

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentItems?layout=Grid");
        var title = page.Locator(".admin-list-grid-row .admin-list-column-title a").First;
        await Assertions.Expect(title).ToBeVisibleAsync();
        var titleText = (await title.InnerTextAsync()).Trim();

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentItems?layout=List");
        await Assertions.Expect(page.Locator("ul.admin-list-list li.list-group-item", new() { HasText = titleText }).First).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "List Blog Post items", Exact = true }).First.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Assertions.Expect(page.Locator("#ci-sortable .admin-list")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("#ci-sortable input[type='checkbox']")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#ci-sortable .admin-list-grid-row, #ci-sortable li.list-group-item").First).ToBeVisibleAsync();

        // The features render one list per category and offer the layout once, beside their filters.
        await page.GotoAndAssertOkAsync("/Admin/Features?layout=Grid");
        await Assertions.Expect(page.Locator(".admin-list-layout-selector")).ToHaveCountAsync(1);
        Assert.True(await page.Locator(".admin-list").CountAsync() > 1, "Expected the features to render one list per category.");
        // A feature is turned with the switch of its Enabled column, and its details open beside the list: it has no
        // select box and no actions.
        Assert.Equal(["Feature", "Enabled"], await HeadersAsync(page));
        await Assertions.Expect(page.Locator(".admin-list-grid-row .admin-list-column-name").First).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("admin-list, admin-list-grid, admin-list-list, admin-list-column")).ToHaveCountAsync(0);
        await VerifyFeatureSearchAsync(page);

        await page.GotoAndAssertOkAsync("/Admin/Features?layout=List");
        await Assertions.Expect(page.Locator("ul.admin-list-list li.list-group-item").First).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".admin-list-grid")).ToHaveCountAsync(0);
        await VerifyFeatureSearchAsync(page);

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    private static async Task VerifyFeatureSearchAsync(IPage page)
    {
        var rows = page.Locator(".admin-list [data-filter-value]");
        Assert.True(await rows.CountAsync() > 0);
        Assert.Equal(await rows.CountAsync(), await page.Locator(".admin-list [data-filter-value][data-is-enabled][data-is-on-demand][data-is-always-enabled]").CountAsync());
        var search = page.Locator("#search-box");
        await search.FillAsync("no-matching-feature-for-admin-list-test");
        await Assertions.Expect(page.Locator(".admin-list [data-filter-value]:visible")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#list-alert")).ToBeVisibleAsync();
        await search.FillAsync(string.Empty);
        await Assertions.Expect(page.Locator(".admin-list [data-filter-value]:visible").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SiteLayout_Grid_RendersEveryListWithViewDefinedColumns()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.EnableFeatureAsync(string.Empty, "OrchardCore.Templates.Assisted");
        await page.EnableFeatureAsync(string.Empty, "OrchardCore.Templates.ShapeTracing");
        await page.SetAdminListSettingsAsync("Grid", allowUserSelection: false);

        foreach (var url in _lists)
        {
            await page.GotoAndAssertOkAsync(url);

            // A list only renders as a grid when its view or providers declare columns. The headers are read rather
            // than seen: a list in a narrow column, e.g. the layers beside their zones, stacks its rows and hides them.
            var headers = await HeadersAsync(page);

            // The features have a switch in their Enabled column instead of actions.
            var lastColumn = url == "/Admin/Features" ? "Enabled" : "Actions";
            Assert.True(headers.Contains(lastColumn), $"Expected {url} to render its list as a grid, but its headers are [{string.Join(", ", headers)}].");

            // A column renders the zone named after it, which the display drivers of the rows fill with their
            // SummaryAdminGrid locations, so a column no driver places a shape in stays empty on every row.
            var emptyColumns = await EmptyColumnsAsync(page);

            Assert.True(emptyColumns.Length == 0, $"Expected every column of {url} to render something on a row, but [{string.Join(", ", emptyColumns)}] render nothing.");
        }

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task ColumnsProvider_ViewDefaults_AddsRemovesReordersAndRestylesColumns()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();
        await page.SetAdminListSettingsAsync("Grid", allowUserSelection: false);

        await page.GotoAndAssertOkAsync("/Admin/Users/Index?columns=override");

        Assert.Equal(["Assigned roles", "Account", "Actions"], await HeadersAsync(page));
        await Assertions.Expect(page.Locator(".admin-list-grid .admin-list-column-select")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".admin-list-grid-row .provider-roles")).ToContainTextAsync("Administrator");
        await Assertions.Expect(page.Locator(".admin-list-grid-row .admin-list-column-account")).ToContainTextAsync("admin");
        Assert.Contains("12rem", await page.Locator(".admin-list-grid-table").GetAttributeAsync("style"));
        await Assertions.Expect(page.Locator(".admin-list-grid-row .provider-roles")).ToHaveClassAsync(new Regex("admin-list-align-center"));

        await page.GotoAndAssertOkAsync("/Admin/Users/Index?columns=override&q=no-matching-admin-list-user");
        Assert.Equal(["Assigned roles", "Account", "Actions"], await HeadersAsync(page));
        await Assertions.Expect(page.Locator(".admin-list-grid-row[role='row']")).ToHaveCountAsync(0);

        await page.GotoAndAssertOkAsync("/Admin/Users/Index");
        Assert.Equal(["", "User", "Roles", "Actions"], await HeadersAsync(page));
        await page.GotoAndAssertOkAsync("/Admin/Roles/Index?columns=override");
        Assert.Equal(["Name", "Kind", "Actions"], await HeadersAsync(page));

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task OptionalLists_ListAndGrid_RenderTheirDeclaredColumns()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        // The features are enabled with the row actions in a dropdown, as another test of the shared site may leave them.
        await page.SetAdminListSettingsAsync("Grid", allowUserSelection: false, actionsLayout: "Menu");
        string[] features =
        [
            "OrchardCore.BackgroundTasks",
            "OrchardCore.AuditTrail",
            "OrchardCore.Notifications",
            "OrchardCore.OpenId.Management",
            "OrchardCore.RateLimits",
            "OrchardCore.Tenants",
            "OrchardCore.Sitemaps",
            "OrchardCore.Workflows",
            "OrchardCore.DataPipelines",
            "OrchardCore.Secrets",
        ];
        foreach (var feature in features)
        {
            await page.EnableFeatureAsync(string.Empty, feature);
        }

        await page.GotoAndAssertOkAsync("/Admin/Workflows/Types/EditProperties");
        await page.GetByLabel("Name", new() { Exact = true }).FillAsync("Functional list workflow");
        await page.ClickSaveAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.GotoAndAssertOkAsync("/Admin/Workflows/Types");
        var editUrl = await page.GetByRole(AriaRole.Link, new() { Name = "Functional list workflow", Exact = true }).GetAttributeAsync("href");
        var workflowTypeId = new Uri(new Uri(page.Url), editUrl).Segments.Last();
        string[] urls =
        [
            "/Admin/BackgroundTasks",
            "/Admin/AuditTrail",
            "/Admin/Notifications",
            "/Admin/OpenId/Application",
            "/Admin/OpenId/Scope",
            "/Admin/RateLimits",
            "/Admin/Tenants",
            "/Admin/SitemapsCache/List",
            "/Admin/Workflows/Types",
            $"/Admin/Workflows/Types/{workflowTypeId}/Instances/Index",
            "/Admin/DataPipelines",
            "/Admin/DataPipelines/Runs",
            "/Admin/Secrets/Index",
        ];
        string[] layouts = ["List", "Grid"];
        foreach (var layout in layouts)
        {
            await page.SetAdminListSettingsAsync(layout, allowUserSelection: false);
            foreach (var url in urls)
            {
                await page.GotoAndAssertOkAsync(url);
                await Assertions.Expect(page.Locator($".admin-list-{layout.ToLowerInvariant()}")).ToHaveCountAsync(1);
                if (layout == "Grid")
                {
                    Assert.Contains("Actions", await HeadersAsync(page));
                }
            }
        }

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task ListPart_OrderingEnabled_ForcesListAndPersistsDraggedRows()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();
        await page.SetAdminListSettingsAsync("Grid", allowUserSelection: true);

        await page.GotoAndAssertOkAsync("/Admin/ContentTypes/Blog/ContentParts/ListPart/Edit");
        await page.GetByLabel("Enable ordering", new() { Exact = true }).CheckAsync();
        await page.ClickSaveAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.GotoAndAssertOkAsync("/Admin/Contents/ContentItems/Blog");
        await page.GetByRole(AriaRole.Link, new() { Name = "List Blog Post items", Exact = true }).First.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var listUrl = QueryHelpers.AddQueryString(page.Url, "layout", "Grid");

        await page.Locator("a[href*='ListPart.ContainerId'][href*='BlogPost']").ClickAsync();
        await page.Locator("#TitlePart_Title").FillAsync("Second ordered blog post");
        await page.ClickPublishAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.GotoAndAssertOkAsync(listUrl);

        var rows = page.Locator("#ci-sortable .admin-list-list > li");
        await Assertions.Expect(rows).ToHaveCountAsync(2);
        await Assertions.Expect(page.Locator("#ci-sortable .admin-list-grid")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#ci-sortable .admin-list-layout-selector")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#ci-sortable input[type='checkbox']")).ToHaveCountAsync(0);
        await Assertions.Expect(rows.Locator(".ui-sortable-handle")).ToHaveCountAsync(2);
        var firstTitle = await rows.Nth(0).Locator(".title a").First.InnerTextAsync();
        var secondTitle = await rows.Nth(1).Locator(".title a").First.InnerTextAsync();
        var handle = rows.Nth(0).Locator(".ui-sortable-handle");
        await handle.ScrollIntoViewIfNeededAsync();
        var firstBox = await handle.BoundingBoxAsync();
        var secondBox = await rows.Nth(1).BoundingBoxAsync();
        Assert.NotNull(firstBox);
        Assert.NotNull(secondBox);

        await page.Mouse.MoveAsync(firstBox.X + (firstBox.Width / 2), firstBox.Y + (firstBox.Height / 2));
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(secondBox.X + (secondBox.Width / 2), secondBox.Y + (secondBox.Height / 2) + 5, new() { Steps = 10 });
        var response = await page.RunAndWaitForResponseAsync(
            () => page.Mouse.UpAsync(),
            value => value.Request.Method == "POST" && value.Url.Contains("/Lists/Order", StringComparison.OrdinalIgnoreCase));

        Assert.True(response.Ok, $"Ordering failed with HTTP {response.Status}.");
        var form = QueryHelpers.ParseQuery(response.Request.PostData);
        Assert.Equal("0", form["oldIndex"]);
        Assert.Equal("1", form["newIndex"]);
        await page.GotoAndAssertOkAsync(listUrl);
        await Assertions.Expect(rows.Nth(0).Locator(".title a").First).ToHaveTextAsync(secondTitle);
        await Assertions.Expect(rows.Nth(1).Locator(".title a").First).ToHaveTextAsync(firstTitle);

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    // The headers of the first grid of the page.
    // The columns, across every grid of the page, whose cells render nothing on any row. A page without rows has none.
    private static Task<string[]> EmptyColumnsAsync(IPage page)
    {
        return page.EvaluateAsync<string[]>("""
            () => {
                const columns = new Map();

                for (const row of document.querySelectorAll('.admin-list-grid .admin-list-grid-row[role="row"]')) {
                    for (const cell of row.querySelectorAll(':scope > [role="cell"]')) {
                        const name = [...cell.classList].find(c => c.startsWith('admin-list-column-'));
                        const content = cell.cloneNode(true);
                        content.querySelectorAll('.admin-list-grid-label').forEach(label => label.remove());
                        // An element with role="img" is content too, e.g. a swatch drawn by its styles with no text.
                        const filled = content.textContent.trim().length > 0 || content.querySelector('input, button, a, img, i, svg, select, [role="img"]') !== null;
                        columns.set(name, columns.get(name) === true || filled);
                    }
                }

                return [...columns].filter(([, filled]) => !filled).map(([name]) => name);
            }
            """);
    }

    private static async Task<string[]> HeadersAsync(IPage page)
    {
        var headers = await page.Locator(".admin-list-grid").First.Locator(".admin-list-grid-header [role='columnheader']").AllTextContentsAsync();

        return headers.Select(header => header.Trim()).ToArray();
    }
}

public sealed class AdminListLayoutTestsFixture : CmsRecipeFixture
{
    public AdminListLayoutTestsFixture()
        : base(builder => builder.Services.AddOrchardCore()
            .ConfigureServices(services => services.AddAdminListColumnsProvider<ColumnOverridesProvider>("Users")))
    {
    }

    protected override string RecipeName => "Blog";

    private sealed class ColumnOverridesProvider : IAdminListColumnsProvider
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ColumnOverridesProvider(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Task PopulateAsync(AdminListColumnsContext context)
        {
            if (_httpContextAccessor.HttpContext.Request.Query["columns"] != "override")
            {
                return Task.CompletedTask;
            }

            context.Remove("Select");
            context.Remove("User");
            var roles = context.Find("Roles");
            roles.Title = new("Assigned roles", "Assigned roles");
            roles.Position = "10";
            roles.Width = "12rem";
            roles.CssClass = "provider-roles";
            roles.Alignment = AdminListColumnAlignment.Center;
            context.Columns.Add(new()
            {
                Name = "Account",
                Title = new("Account", "Account"),
                Position = "25",
                Zones = ["User"],
            });

            return Task.CompletedTask;
        }
    }
}
