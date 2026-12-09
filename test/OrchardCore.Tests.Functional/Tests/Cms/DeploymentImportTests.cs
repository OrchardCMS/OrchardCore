using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using OrchardCore.Tests.Functional.Helpers;

namespace OrchardCore.Tests.Functional.Tests.Cms;

public sealed class DeploymentImportTests : CmsTestBase<DeploymentPlanStepOrderTestsFixture>, IClassFixture<DeploymentPlanStepOrderTestsFixture>
{
    public DeploymentImportTests(DeploymentPlanStepOrderTestsFixture fixture) : base(fixture) { }

    [Fact]
    public async Task ImportPage_TogglesBetweenJsonAndFileInputs()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Index");

        var jsonRadio = page.Locator("#Source_Json");
        var fileRadio = page.Locator("#Source_File");
        var jsonGroup = page.Locator("#Json_group");
        var fileGroup = page.Locator("#ImportedPackage_group");
        var hiddenPattern = new Regex(@"\bd-none\b");

        await Assertions.Expect(jsonRadio).ToBeCheckedAsync();
        await Assertions.Expect(fileRadio).Not.ToBeCheckedAsync();
        await Assertions.Expect(jsonGroup).Not.ToHaveClassAsync(hiddenPattern);
        await Assertions.Expect(fileGroup).ToHaveClassAsync(hiddenPattern);

        await fileRadio.CheckAsync();

        await Assertions.Expect(fileRadio).ToBeCheckedAsync();
        await Assertions.Expect(jsonGroup).ToHaveClassAsync(hiddenPattern);
        await Assertions.Expect(fileGroup).Not.ToHaveClassAsync(hiddenPattern);

        await jsonRadio.CheckAsync();

        await Assertions.Expect(jsonRadio).ToBeCheckedAsync();
        await Assertions.Expect(jsonGroup).Not.ToHaveClassAsync(hiddenPattern);
        await Assertions.Expect(fileGroup).ToHaveClassAsync(hiddenPattern);

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task LegacyJsonRoute_RedirectsToUnifiedImportPage()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Json");

        await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"/Admin/DeploymentPlan/Import/Index$"));
        await Assertions.Expect(page.Locator("#Source_Json")).ToBeCheckedAsync();

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task ImportPage_InvalidJson_ShowsValidationErrorAndKeepsJsonSelected()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Index");

        var codeMirrorInput = page.Locator("#Json_group .CodeMirror .CodeMirror-code");
        await Assertions.Expect(codeMirrorInput).ToBeVisibleAsync();
        await codeMirrorInput.ClickAsync();
        await page.Keyboard.TypeAsync("{invalid");

        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Import" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator("#Source_Json")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#Json_group")).Not.ToHaveClassAsync(new Regex(@"\bd-none\b"));
        await Assertions.Expect(page.Locator("#Json_group .field-validation-error")).ToContainTextAsync("The recipe is written in an incorrect JSON format.");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task ImportPage_ValidJson_ImportsAndShowsSuccessNotification()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Index");

        var codeMirrorInput = page.Locator("#Json_group .CodeMirror .CodeMirror-code");
        await Assertions.Expect(codeMirrorInput).ToBeVisibleAsync();
        await codeMirrorInput.ClickAsync();
        await page.Keyboard.TypeAsync("""{"steps":[]}""");

        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Import" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator(".toast.message-success")).ToContainTextAsync("Recipe imported successfully.");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task ImportPage_FileSourceMissingFile_ShowsValidationErrorAndKeepsFileSelected()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Index");

        await page.Locator("#Source_File").CheckAsync();
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Import" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator("#Source_File")).ToBeCheckedAsync();
        await Assertions.Expect(page.Locator("#Json_group")).ToHaveClassAsync(new Regex(@"\bd-none\b"));
        await Assertions.Expect(page.Locator("#ImportedPackage_group")).Not.ToHaveClassAsync(new Regex(@"\bd-none\b"));
        await Assertions.Expect(page.Locator("#ImportedPackage_group .field-validation-error")).ToContainTextAsync("Please add a file to import.");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }

    [Fact]
    public async Task ImportPage_ValidJsonFile_ImportsAndShowsSuccessNotification()
    {
        var page = await Fixture.CreatePageAsync();
        await page.LoginAsync();
        var consoleErrors = page.CollectConsoleErrors();

        await page.GotoAndAssertOkAsync("/Admin/DeploymentPlan/Import/Index");

        await page.Locator("#Source_File").CheckAsync();
        await page.Locator("#ImportedPackage").SetInputFilesAsync(new FilePayload
        {
            Name = "recipe.json",
            MimeType = "application/json",
            Buffer = Encoding.UTF8.GetBytes("""{"steps":[]}"""),
        });

        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Import" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Assertions.Expect(page.Locator(".toast.message-success")).ToContainTextAsync("Recipe imported successfully.");

        Assert.Empty(consoleErrors);
        await page.CloseAsync();
    }
}
