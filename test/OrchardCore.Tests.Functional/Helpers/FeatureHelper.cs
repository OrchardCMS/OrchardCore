using Microsoft.Playwright;

namespace OrchardCore.Tests.Functional.Helpers;

public static class FeatureHelper
{
    public static Task EnableFeatureAsync(this IPage page, string prefix, string featureName)
    {
        return page.SetFeatureStateAsync(prefix, featureName, true);
    }

    public static Task DisableFeatureAsync(this IPage page, string prefix, string featureName)
    {
        return page.SetFeatureStateAsync(prefix, featureName, false);
    }

    /// <summary>
    /// Returns the switch of a feature on the features page.
    /// </summary>
    public static ILocator FeatureToggle(this IPage page, string featureName)
    {
        return page.Locator($"#feature-toggle-{featureName.Replace('.', '_')}");
    }

    private static async Task SetFeatureStateAsync(this IPage page, string prefix, string featureName, bool enabled)
    {
        await page.GotoAsync($"{prefix}/Admin/Features");

        var toggle = page.FeatureToggle(featureName);

        if (await toggle.IsCheckedAsync() == enabled)
        {
            return;
        }

        // Turns the switch, saves, and confirms the changes in the dialog listing them.
        await toggle.SetCheckedAsync(enabled);
        await page.Locator("#features-save").ClickAsync();

        // The save posts the form and redirects to the features page; wait for that page so a caller navigating
        // away immediately afterwards cannot cancel the in-flight request.
        await page.RunAndWaitForResponseAsync(
            () => page.Locator("#modalOkButton").ClickAsync(),
            response => response.Request.RedirectedFrom?.Method == "POST");

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
