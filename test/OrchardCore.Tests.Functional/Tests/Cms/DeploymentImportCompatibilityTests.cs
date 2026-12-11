using System.Text.RegularExpressions;
using Microsoft.Playwright;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

public sealed class DeploymentImportCompatibilityTests : CmsTestBase<DeploymentPlanStepOrderTestsFixture>, IClassFixture<DeploymentPlanStepOrderTestsFixture>
{
    public DeploymentImportCompatibilityTests(DeploymentPlanStepOrderTestsFixture fixture) : base(fixture) { }

    [Fact]
    public async Task LegacyJsonImportRoute_RedirectsToUnifiedImportPage()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Json");

        await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"/Admin/DeploymentPlan/Import/Index$"));
        await Assertions.Expect(page.Locator("#import-method-json")).ToBeCheckedAsync();

        await page.CloseAsync();
    }
}
