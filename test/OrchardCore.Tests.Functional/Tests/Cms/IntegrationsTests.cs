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
