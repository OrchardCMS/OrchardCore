using Microsoft.Playwright;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

public sealed class IntegrationsTests : CmsTestBase, IClassFixture<CmsSetupFixture>
{
    private IPage _page;
    private List<string> _consoleErrors = [];

    protected override string RecipeName => "Blank";

    public IntegrationsTests(CmsSetupFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task AddingSmtpIntegration_CreatesAndEditsTheIntegration()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        // The Email feature exposes the Email integrations, and enables the Integrations feature it depends on.
        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Email");
        await _page.AddIntegrationAsync(Tenant.Prefix, "OrchardCore.Email.Smtp");

        await Assertions.Expect(_page.Locator("#Integration_Name")).ToHaveValueAsync("SMTP");
        await _page.Locator("#Integration_Name").FillAsync("Company SMTP");
        await _page.Locator("#Integration_SmtpSettings_DefaultSender").FillAsync("sender@example.com");
        await _page.Locator("#Integration_SmtpSettings_Host").FillAsync("smtp.example.com");
        await _page.ClickSaveAsync();

        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Company SMTP");
        var link = _page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Company SMTP", Exact = true });
        await Assertions.Expect(link).ToBeVisibleAsync();

        await link.ClickAsync();
        await Assertions.Expect(_page.Locator("#Integration_SmtpSettings_Host")).ToHaveValueAsync("smtp.example.com");
        await Assertions.Expect(_page.Locator("#Integration_SmtpSettings_DefaultSender")).ToHaveValueAsync("sender@example.com");
    }

    [Fact]
    public async Task AddIntegrationDialog_FilterByTypeAndSearch_ShowsMatchingProviders()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Email");
        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Sms");

        await _page.GotoAsync($"{Tenant.Prefix}/Admin/integrations");
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Add integration" }).ClickAsync();

        var dialog = _page.Locator("#modalAddIntegration");
        var smtp = ProviderCard(dialog, "OrchardCore.Email.Smtp");
        var azureEmail = ProviderCard(dialog, "OrchardCore.Email.Azure");
        var twilio = ProviderCard(dialog, "OrchardCore.Sms.Twilio");
        var azureSms = ProviderCard(dialog, "OrchardCore.Sms.Azure");

        await Assertions.Expect(smtp).ToBeVisibleAsync();
        await Assertions.Expect(twilio).ToBeVisibleAsync();

        // Selecting a type shows only its providers.
        await dialog.Locator("[data-integration-type-filter='Sms']").ClickAsync();
        await Assertions.Expect(twilio).ToBeVisibleAsync();
        await Assertions.Expect(azureSms).ToBeVisibleAsync();
        await Assertions.Expect(smtp).ToBeHiddenAsync();
        await Assertions.Expect(dialog.Locator("section[data-integration-type='Email']")).ToBeHiddenAsync();

        // The search applies to the providers of the selected type.
        await dialog.Locator("#integration-provider-search").FillAsync("azure");
        await Assertions.Expect(azureSms).ToBeVisibleAsync();
        await Assertions.Expect(twilio).ToBeHiddenAsync();
        await Assertions.Expect(azureEmail).ToBeHiddenAsync();

        // All the types keep the search, and show the providers of every type, grouped by type.
        await dialog.Locator("[data-integration-type-filter='all']").ClickAsync();
        await Assertions.Expect(azureSms).ToBeVisibleAsync();
        await Assertions.Expect(azureEmail).ToBeVisibleAsync();
        await Assertions.Expect(smtp).ToBeHiddenAsync();
        await Assertions.Expect(dialog.Locator("section[data-integration-type='Email'] h5")).ToBeVisibleAsync();

        await dialog.Locator("#integration-provider-search").FillAsync("no such provider");
        await Assertions.Expect(dialog.Locator("#integration-provider-empty")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task IntegrationsList_FilterByType_ListsTheIntegrationsOfTheType()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Email");
        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Sms");

        await _page.AddIntegrationAsync(Tenant.Prefix, "OrchardCore.Email.Smtp");
        await _page.Locator("#Integration_Name").FillAsync("Filter SMTP");
        await _page.Locator("#Integration_SmtpSettings_DefaultSender").FillAsync("sender@example.com");
        await _page.Locator("#Integration_SmtpSettings_Host").FillAsync("smtp.example.com");
        await _page.ClickSaveAsync();
        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Filter SMTP");

        await _page.AddIntegrationAsync(Tenant.Prefix, "OrchardCore.Sms.Twilio");
        await _page.Locator("#Integration_Name").FillAsync("Filter Twilio");
        await _page.Locator("#Integration_TwilioSettings_PhoneNumber").FillAsync("+12025550143");
        await _page.Locator("#Integration_TwilioSettings_AccountSID").FillAsync("AC00000000000000000000000000000000");
        await _page.Locator("#Integration_TwilioSettings_AuthToken").FillAsync("test-token");
        await _page.ClickSaveAsync();
        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Filter Twilio");

        var smtpLink = _page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Filter SMTP", Exact = true });
        var twilioLink = _page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Filter Twilio", Exact = true });

        await Assertions.Expect(smtpLink).ToBeVisibleAsync();
        await Assertions.Expect(twilioLink).ToBeVisibleAsync();

        // Choosing a type in the toolbar reloads the list with the integrations of that type.
        await _page.Locator("#integration-type-filter").SelectOptionAsync("Sms", new LocatorSelectOptionOptions { Force = true });
        await _page.WaitForURLAsync(new System.Text.RegularExpressions.Regex(@"Options\.Type=Sms"));
        await Assertions.Expect(twilioLink).ToBeVisibleAsync();
        await Assertions.Expect(smtpLink).ToHaveCountAsync(0);

        await _page.GotoAsync($"{Tenant.Prefix}/Admin/integrations?Options.Type=Email");
        await Assertions.Expect(smtpLink).ToBeVisibleAsync();
        await Assertions.Expect(twilioLink).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task CreatingTwilioIntegration_AfterAValidationError_KeepsTheAuthToken()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Sms");
        await _page.AddIntegrationAsync(Tenant.Prefix, "OrchardCore.Sms.Twilio");

        await _page.Locator("#Integration_Name").FillAsync("Kept token");
        await _page.Locator("#Integration_TwilioSettings_PhoneNumber").FillAsync("not a phone number");
        await _page.Locator("#Integration_TwilioSettings_AccountSID").FillAsync("AC00000000000000000000000000000000");
        await _page.Locator("#Integration_TwilioSettings_AuthToken").FillAsync("test-token");
        await _page.ClickSaveAsync();

        await Assertions.Expect(_page.Locator(".validation-summary-errors")).ToContainTextAsync("valid phone number");

        // The token entered before the error is kept, so it doesn't have to be typed again.
        await _page.Locator("#Integration_TwilioSettings_PhoneNumber").FillAsync("+12025550143");
        await _page.ClickSaveAsync();

        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Kept token");
    }

    [Fact]
    public async Task IntegrationsList_SetAsDefault_MovesTheDefaultBadge()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Email");

        foreach (var name in new[] { "First SMTP", "Second SMTP" })
        {
            await _page.AddIntegrationAsync(Tenant.Prefix, "OrchardCore.Email.Smtp");
            await _page.Locator("#Integration_Name").FillAsync(name);
            await _page.Locator("#Integration_SmtpSettings_DefaultSender").FillAsync("sender@example.com");
            await _page.Locator("#Integration_SmtpSettings_Host").FillAsync("smtp.example.com");
            await _page.ClickSaveAsync();
            await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync(name);
        }

        var first = _page.Locator(".item").Filter(new LocatorFilterOptions { HasText = "First SMTP" });
        var second = _page.Locator(".item").Filter(new LocatorFilterOptions { HasText = "Second SMTP" });

        // The first email integration becomes the default one.
        await Assertions.Expect(first.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(second.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToHaveCountAsync(0);

        // The action is in the dropdown of the row, whose items the admin script posts when they are clicked.
        await second.Locator("a[href*='/integrations/default/']").DispatchEventAsync("click");

        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Second SMTP");
        await Assertions.Expect(second.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(first.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToHaveCountAsync(0);
    }

    private static ILocator ProviderCard(ILocator dialog, string providerName)
        => dialog.Locator("[data-integration-provider]").Filter(new LocatorFilterOptions
        {
            Has = dialog.Page.Locator($"form[action$='/integrations/add/{providerName}']"),
        });

    public override async ValueTask DisposeAsync()
    {
        try
        {
            if (_page != null)
            {
                await _page.CloseAsync();
            }

            Assert.Empty(_consoleErrors);
        }
        finally
        {
            await base.DisposeAsync();
        }
    }
}
