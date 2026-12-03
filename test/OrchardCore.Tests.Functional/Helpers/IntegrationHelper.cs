using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace OrchardCore.Tests.Functional.Helpers;

public static class IntegrationHelper
{
    /// <summary>
    /// Opens the "Configure Integrations" dialog of the Integrations page.
    /// </summary>
    public static async Task<ILocator> OpenConfigureIntegrationsDialogAsync(this IPage page, string prefix)
    {
        await page.GotoAsync($"{prefix}/Admin/integrations");
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Configure Integrations" }).ClickAsync();

        var dialog = page.Locator("#modalAddIntegration");
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        return dialog;
    }

    /// <summary>
    /// Gets the card of a provider in the "Configure Integrations" dialog.
    /// </summary>
    public static ILocator ProviderCard(this ILocator dialog, string providerName)
        => dialog.Locator("[data-integration-provider]").Filter(new LocatorFilterOptions
        {
            Has = dialog.Page.Locator($"a[href$='/integrations/configure/{providerName}']"),
        });

    /// <summary>
    /// Configures a provider from the "Configure Integrations" dialog, which opens the editor of its integration or the
    /// list of its integrations, without enabling the provider.
    /// </summary>
    public static async Task ConfigureIntegrationAsync(this IPage page, string prefix, string providerName)
    {
        var dialog = await page.OpenConfigureIntegrationsDialogAsync(prefix);

        await dialog.Locator($"a[href$='/integrations/configure/{providerName}']").ClickAsync();

        var escaped = Regex.Escape(providerName);
        await page.WaitForURLAsync(new Regex($"/integrations/(create/{escaped}|provider/{escaped}|edit/[^/?]+)$"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    /// <summary>
    /// Opens the page creating an integration of a provider: the editor of a provider that has a single integration,
    /// or a new instance of a provider that can have several ones.
    /// </summary>
    public static async Task AddIntegrationAsync(this IPage page, string prefix, string providerName)
    {
        await page.ConfigureIntegrationAsync(prefix, providerName);

        if (page.Url.Contains("/integrations/provider/", StringComparison.OrdinalIgnoreCase))
        {
            await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Add Instance", Exact = true }).ClickAsync();
        }

        await page.WaitForURLAsync(new Regex($"/integrations/create/{Regex.Escape(providerName)}$"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
