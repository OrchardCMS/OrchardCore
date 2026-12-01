using Microsoft.Playwright;

namespace OrchardCore.Tests.Functional.Helpers;

public static class IntegrationHelper
{
    /// <summary>
    /// Opens the page creating an integration of a provider, from the Integrations page, which enables the provider
    /// when it isn't enabled yet.
    /// </summary>
    public static async Task AddIntegrationAsync(this IPage page, string prefix, string providerName)
    {
        await page.GotoAsync($"{prefix}/Admin/integrations");
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Add integration" }).ClickAsync();
        await page.Locator($"#modalAddIntegration form[action$='/integrations/add/{providerName}'] button[type='submit']").ClickAsync();

        await page.WaitForURLAsync(new System.Text.RegularExpressions.Regex($"/integrations/create/{System.Text.RegularExpressions.Regex.Escape(providerName)}$"));
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
