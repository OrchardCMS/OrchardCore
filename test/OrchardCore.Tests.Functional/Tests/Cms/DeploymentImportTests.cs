using System.Text;
using Microsoft.Playwright;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

public sealed class DeploymentImportTests : CmsTestBase<DeploymentPlanStepOrderTestsFixture>, IClassFixture<DeploymentPlanStepOrderTestsFixture>
{
    public DeploymentImportTests(DeploymentPlanStepOrderTestsFixture fixture) : base(fixture) { }

    [Fact]
    public async Task JsonImport_InvalidJson_ShowsValidationErrorAndKeepsText()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Json");

        var codeMirrorInput = page.Locator(".CodeMirror .CodeMirror-code");
        await Assertions.Expect(codeMirrorInput).ToBeVisibleAsync();
        await codeMirrorInput.ClickAsync();
        await page.Keyboard.TypeAsync("{invalid");

        await page.Locator("button.import").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator(".ocat-end .field-validation-error")).ToContainTextAsync("The recipe is written in an incorrect JSON format.");
        await Assertions.Expect(page.Locator(".CodeMirror-code")).ToContainTextAsync("{invalid");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task JsonImport_ValidJson_ImportsAndShowsSuccessNotification()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Json");

        var codeMirrorInput = page.Locator(".CodeMirror .CodeMirror-code");
        await Assertions.Expect(codeMirrorInput).ToBeVisibleAsync();
        await codeMirrorInput.ClickAsync();
        await page.Keyboard.TypeAsync("""{"steps":[]}""");

        await page.Locator("button.import").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator(".toast.message-success")).ToContainTextAsync("Recipe imported successfully!");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task PackageImport_MissingFile_ShowsValidationError()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Index");

        await page.Locator("button.import").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator(".ocat-end .field-validation-error")).ToContainTextAsync("Please add a file to import.");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task PackageImport_ValidJsonFile_ImportsAndShowsSuccessNotification()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Index");

        await page.Locator("#ImportedPackage").SetInputFilesAsync(new FilePayload
        {
            Name = "recipe.json",
            MimeType = "application/json",
            Buffer = Encoding.UTF8.GetBytes("""{"steps":[]}"""),
        });

        await page.Locator("button.import").ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator(".toast.message-success")).ToContainTextAsync("Deployment package imported.");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }
}
