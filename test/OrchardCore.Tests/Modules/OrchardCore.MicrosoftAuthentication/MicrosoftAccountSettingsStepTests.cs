using System.Text.Json.Nodes;
using OrchardCore.Deployment;
using OrchardCore.Microsoft.Authentication.Deployment;
using OrchardCore.Microsoft.Authentication.Recipes;
using OrchardCore.Microsoft.Authentication.Services;
using OrchardCore.Microsoft.Authentication.Settings;
using OrchardCore.Recipes.Models;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.MicrosoftAuthentication;

public class MicrosoftAccountSettingsStepTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_FlatOrNestedSettings_UpdatesSettings(bool nested)
    {
        // Arrange
        var values = new JsonObject
        {
            ["AppId"] = "my_app",
            ["AppSecret"] = "my_protected_secret",
            ["CallbackPath"] = "/signin-account",
        };

        var step = nested ? new JsonObject { [nameof(MicrosoftAccountSettings)] = values } : values;
        step["name"] = nameof(MicrosoftAccountSettings);

        // Act
        var settings = await ExecuteStepAsync(step);

        // Assert
        Assert.Equal("my_app", settings.AppId);
        Assert.Equal("my_protected_secret", settings.AppSecret);
        Assert.Equal("/signin-account", settings.CallbackPath);
    }

    [Fact]
    public async Task ExecuteAsync_ExportedDeploymentStep_RestoresSettings()
    {
        // Arrange
        var settings = new MicrosoftAccountSettings
        {
            AppId = "my_app",
            AppSecret = "my_protected_secret",
            CallbackPath = "/signin-account",
        };

        var microsoftAccountService = new Mock<IMicrosoftAccountService>();
        microsoftAccountService
            .Setup(m => m.GetSettingsAsync())
            .ReturnsAsync(settings);

        var fileBuilder = new MemoryFileBuilder();
        var result = new DeploymentPlanResult(fileBuilder, new RecipeDescriptor());

        await new MicrosoftAccountDeploymentSource(microsoftAccountService.Object)
            .ProcessDeploymentStepAsync(new MicrosoftAccountDeploymentStep(), result);
        await result.FinalizeAsync();

        var recipe = JsonNode.Parse(fileBuilder.GetFileContents("Recipe.json", Encoding.UTF8));

        // Act
        var updatedSettings = await ExecuteStepAsync((JsonObject)recipe["steps"][0]);

        // Assert
        Assert.Equal(settings.AppId, updatedSettings.AppId);
        Assert.Equal(settings.AppSecret, updatedSettings.AppSecret);
        Assert.Equal(settings.CallbackPath, updatedSettings.CallbackPath);
    }

    private static async Task<MicrosoftAccountSettings> ExecuteStepAsync(JsonObject step)
    {
        var settings = new MicrosoftAccountSettings();

        var microsoftAccountService = new Mock<IMicrosoftAccountService>();
        microsoftAccountService
            .Setup(m => m.LoadSettingsAsync())
            .ReturnsAsync(settings);

        await new MicrosoftAccountSettingsStep(microsoftAccountService.Object).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = step["name"].GetValue<string>(),
            Step = step,
        });

        microsoftAccountService.Verify(m => m.UpdateSettingsAsync(settings), Times.Once);

        return settings;
    }
}
