using Microsoft.Playwright;

namespace OrchardCore.Tests.Functional.Helpers;

public static class FeatureHelper
{
    public static async Task EnableFeatureAsync(this IPage page, string prefix, string featureName)
    {
        await page.GotoAsync($"{prefix}/Admin/Features");
        await ClickFeatureActionAsync(page, $"#btn-enable-{featureName.Replace('.', '_')}");

        // The click submits a form; wait for the resulting navigation so a caller navigating
        // away immediately afterwards cannot cancel the in-flight enable request.
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public static async Task DisableFeatureAsync(this IPage page, string prefix, string featureName)
    {
        await page.GotoAsync($"{prefix}/Admin/Features");
        await ClickFeatureActionAsync(page, $"#btn-disable-{featureName.Replace('.', '_')}");
        await page.Locator("#modalOkButton").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    // With the 'Menu' actions layout of the admin lists, the row actions are in a closed dropdown that is opened first.
    private static async Task ClickFeatureActionAsync(IPage page, string selector)
    {
        var action = page.Locator(selector);
        var menu = page.Locator(".admin-list-actions-menu").Filter(new() { Has = action });
        if (await menu.CountAsync() > 0 && !await action.IsVisibleAsync())
        {
            await menu.Locator(":scope > [data-bs-toggle='dropdown']").ClickAsync();
        }

        await action.ClickAsync();
    }
}
