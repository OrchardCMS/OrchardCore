using System.Text.Json.Nodes;
using OrchardCore.Deployment;
using OrchardCore.Microsoft.Authentication.Deployment;
using OrchardCore.Microsoft.Authentication.Recipes;
using OrchardCore.Microsoft.Authentication.Services;
using OrchardCore.Microsoft.Authentication.Settings;
using OrchardCore.Recipes.Models;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.MicrosoftAuthentication;

public class AzureADSettingsStepTests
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
            ["TenantId"] = "my_tenant",
            ["DisplayName"] = "My Company account",
            ["CallbackPath"] = "/signin-entra",
        };

        var step = nested ? new JsonObject { [nameof(AzureADSettings)] = values } : values;
        step["name"] = nameof(AzureADSettings);

        // Act
        var settings = await ExecuteStepAsync(step);

        // Assert
        Assert.Equal("my_app", settings.AppId);
        Assert.Equal("my_tenant", settings.TenantId);
        Assert.Equal("My Company account", settings.DisplayName);
        Assert.Equal("/signin-entra", settings.CallbackPath);
    }

    [Fact]
    public async Task ExecuteAsync_ExportedDeploymentStep_RestoresSettings()
    {
        // Arrange
        var settings = new AzureADSettings
        {
            AppId = "my_app",
            TenantId = "my_tenant",
            DisplayName = "My Company account",
            CallbackPath = "/signin-entra",
        };

        var azureADService = new Mock<IAzureADService>();
        azureADService
            .Setup(m => m.GetSettingsAsync())
            .ReturnsAsync(settings);

        var fileBuilder = new MemoryFileBuilder();
        var result = new DeploymentPlanResult(fileBuilder, new RecipeDescriptor());

        await new AzureADDeploymentSource(azureADService.Object)
            .ProcessDeploymentStepAsync(new AzureADDeploymentStep(), result);
        await result.FinalizeAsync();

        var recipe = JsonNode.Parse(fileBuilder.GetFileContents("Recipe.json", Encoding.UTF8));

        // Act
        var updatedSettings = await ExecuteStepAsync((JsonObject)recipe["steps"][0]);

        // Assert
        Assert.Equal(settings.AppId, updatedSettings.AppId);
        Assert.Equal(settings.TenantId, updatedSettings.TenantId);
        Assert.Equal(settings.DisplayName, updatedSettings.DisplayName);
        Assert.Equal(settings.CallbackPath, updatedSettings.CallbackPath);
    }

    private static async Task<AzureADSettings> ExecuteStepAsync(JsonObject step)
    {
        var settings = new AzureADSettings();

        var azureADService = new Mock<IAzureADService>();
        azureADService
            .Setup(m => m.LoadSettingsAsync())
            .ReturnsAsync(settings);

        await new AzureADSettingsStep(azureADService.Object).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = step["name"].GetValue<string>(),
            Step = step,
        });

        azureADService.Verify(m => m.UpdateSettingsAsync(settings), Times.Once);

        return settings;
    }
}
