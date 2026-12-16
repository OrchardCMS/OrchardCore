using System.Text.RegularExpressions;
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

        // SMTP can have several integrations, so it returns to the list of its instances.
        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Company SMTP");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/integrations/provider/OrchardCore.Email.Smtp"));
        var link = _page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Company SMTP", Exact = true });
        await Assertions.Expect(link).ToBeVisibleAsync();

        await link.ClickAsync();
        await Assertions.Expect(_page.Locator("#Integration_SmtpSettings_Host")).ToHaveValueAsync("smtp.example.com");
        await Assertions.Expect(_page.Locator("#Integration_SmtpSettings_DefaultSender")).ToHaveValueAsync("sender@example.com");
    }

    [Fact]
    public async Task ConfiguringAProvider_EnablesItOnlyWhenTheIntegrationIsSaved()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Email");

        var dialog = await _page.OpenConfigureIntegrationsDialogAsync(Tenant.Prefix);
        await Assertions.Expect(dialog.Locator(".modal-title")).ToHaveTextAsync("Configure Integrations");
        await Assertions.Expect(dialog.ProviderCard("OrchardCore.Email.Smtp").Locator("[data-provider-enabled='false']")).ToHaveCountAsync(1);

        // Opening the editor doesn't enable the provider.
        await _page.AddIntegrationAsync(Tenant.Prefix, "OrchardCore.Email.Smtp");
        await Assertions.Expect(_page.Locator("#Integration_SmtpSettings_Host")).ToBeVisibleAsync();

        dialog = await _page.OpenConfigureIntegrationsDialogAsync(Tenant.Prefix);
        await Assertions.Expect(dialog.ProviderCard("OrchardCore.Email.Smtp").Locator("[data-provider-enabled='false']")).ToHaveCountAsync(1);

        // Saving the first integration enables the provider.
        await _page.AddIntegrationAsync(Tenant.Prefix, "OrchardCore.Email.Smtp");
        await _page.Locator("#Integration_SmtpSettings_DefaultSender").FillAsync("sender@example.com");
        await _page.Locator("#Integration_SmtpSettings_Host").FillAsync("smtp.example.com");
        await _page.ClickSaveAsync();
        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("SMTP");

        dialog = await _page.OpenConfigureIntegrationsDialogAsync(Tenant.Prefix);
        await Assertions.Expect(dialog.ProviderCard("OrchardCore.Email.Smtp").Locator("[data-provider-enabled='true']")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task ConfiguringASingleInstanceProvider_OpensItsOnlyIntegration()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Integrations");

        // Google reCAPTCHA has a single integration: Configure opens its editor directly.
        await _page.ConfigureIntegrationAsync(Tenant.Prefix, "OrchardCore.ReCaptcha");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/integrations/create/OrchardCore.ReCaptcha$"));

        await _page.Locator("#Integration_ReCaptchaSettings_SiteKey").FillAsync("site-key");
        await _page.Locator("#Integration_ReCaptchaSettings_SecretKey").FillAsync("secret-key");
        await _page.ClickSaveAsync();

        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Google reCAPTCHA");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/Admin/integrations$"));
        await Assertions.Expect(_page.Locator(".item[data-provider='OrchardCore.ReCaptcha']")).ToHaveCountAsync(1);

        // Configuring it again edits the integration it has instead of adding another one.
        await _page.ConfigureIntegrationAsync(Tenant.Prefix, "OrchardCore.ReCaptcha");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/integrations/edit/[^/]+$"));
        await Assertions.Expect(_page.Locator("#Integration_ReCaptchaSettings_SiteKey")).ToHaveValueAsync("site-key");

        // The single integration can't be duplicated from its create page either.
        await _page.GotoAsync($"{Tenant.Prefix}/Admin/integrations/create/OrchardCore.ReCaptcha");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/integrations/edit/[^/]+$"));
    }

    [Fact]
    public async Task ConfigureIntegrationsDialog_FilterByTypeAndSearch_ShowsMatchingProviders()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Email");
        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Sms");

        var dialog = await _page.OpenConfigureIntegrationsDialogAsync(Tenant.Prefix);
        var smtp = dialog.ProviderCard("OrchardCore.Email.Smtp");
        var azureEmail = dialog.ProviderCard("OrchardCore.Email.Azure");
        var twilio = dialog.ProviderCard("OrchardCore.Sms.Twilio");
        var azureSms = dialog.ProviderCard("OrchardCore.Sms.Azure");

        await Assertions.Expect(smtp).ToBeVisibleAsync();
        await Assertions.Expect(twilio).ToBeVisibleAsync();
        await Assertions.Expect(smtp.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Configure", Exact = true })).ToBeVisibleAsync();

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
    public async Task IntegrationsList_FilterByType_ListsTheProvidersOfTheType()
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

        // The list has one row per provider.
        var smtpRow = _page.Locator(".item[data-provider='OrchardCore.Email.Smtp']");
        var twilioRow = _page.Locator(".item[data-provider='OrchardCore.Sms.Twilio']");

        await Assertions.Expect(smtpRow).ToHaveCountAsync(1);
        await Assertions.Expect(smtpRow).ToContainTextAsync("1 instance");
        await Assertions.Expect(twilioRow).ToContainTextAsync("Filter Twilio");

        // Choosing a type in the toolbar reloads the list with the providers of that type.
        await _page.Locator("#integration-type-filter").SelectOptionAsync("Sms", new LocatorSelectOptionOptions { Force = true });
        await _page.WaitForURLAsync(new Regex(@"Options\.Type=Sms"));
        await Assertions.Expect(twilioRow).ToHaveCountAsync(1);
        await Assertions.Expect(smtpRow).ToHaveCountAsync(0);

        await _page.GotoAsync($"{Tenant.Prefix}/Admin/integrations?Options.Type=Email");
        await Assertions.Expect(smtpRow).ToHaveCountAsync(1);
        await Assertions.Expect(twilioRow).ToHaveCountAsync(0);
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
    public async Task SmtpInstances_SecondInstanceSetAsDefault_MovesTheDefaultBadge()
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

        // The instances are listed on the page of the provider.
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/integrations/provider/OrchardCore.Email.Smtp"));

        var first = _page.Locator(".item").Filter(new LocatorFilterOptions { HasText = "First SMTP" });
        var second = _page.Locator(".item").Filter(new LocatorFilterOptions { HasText = "Second SMTP" });

        // The first email integration becomes the default one.
        await Assertions.Expect(first.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(second.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToHaveCountAsync(0);

        // The action is in the dropdown of the row, whose items the admin script posts when they are clicked.
        await second.Locator("a[href*='/integrations/default/']").DispatchEventAsync("click");

        // The page of the provider is shown again.
        await Assertions.Expect(_page.Locator(".message-success")).ToContainTextAsync("Second SMTP");
        await Assertions.Expect(_page).ToHaveURLAsync(new Regex("/integrations/provider/OrchardCore.Email.Smtp"));
        await Assertions.Expect(second.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(first.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToHaveCountAsync(0);

        // The Integrations page shows one row for SMTP, holding the default email integration.
        await _page.GotoAsync($"{Tenant.Prefix}/Admin/integrations");
        var smtpRow = _page.Locator(".item[data-provider='OrchardCore.Email.Smtp']");
        await Assertions.Expect(smtpRow).ToContainTextAsync("2 instances");
        await Assertions.Expect(smtpRow.GetByText("Default", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task EmailAndSmsSettingsPages_AreRemoved()
    {
        _page = await Fixture.CreatePageAsync();
        await _page.LoginAsync(Tenant.Prefix);
        _consoleErrors = _page.CollectConsoleErrors();

        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Email");
        await _page.EnableFeatureAsync(Tenant.Prefix, "OrchardCore.Sms");

        // The default integrations are chosen from Tools > Integrations, so the menu has no settings page for them.
        await _page.GotoAsync($"{Tenant.Prefix}/Admin");
        var menu = _page.Locator("#adminMenu");
        await Assertions.Expect(menu.Locator("a[href$='/Admin/Settings/email']")).ToHaveCountAsync(0);
        await Assertions.Expect(menu.Locator("a[href$='/Admin/Settings/sms']")).ToHaveCountAsync(0);

        // The test pages are kept.
        await Assertions.Expect(menu.Locator("a[href$='/Admin/Email/Test']")).ToHaveCountAsync(1);
        await Assertions.Expect(menu.Locator("a[href$='/Admin/sms/test']")).ToHaveCountAsync(1);
    }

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
