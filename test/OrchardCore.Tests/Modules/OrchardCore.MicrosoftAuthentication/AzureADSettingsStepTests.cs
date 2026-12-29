using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using OrchardCore.Deployment;
using OrchardCore.Entities;
using OrchardCore.Microsoft.Authentication.Deployment;
using OrchardCore.Microsoft.Authentication.Recipes;
using OrchardCore.Microsoft.Authentication.Services;
using OrchardCore.Microsoft.Authentication.Settings;
using OrchardCore.Recipes.Models;
using OrchardCore.Settings;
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
            ["SaveTokens"] = true,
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
        Assert.True(settings.SaveTokens);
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
            SaveTokens = true,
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
        Assert.Equal(settings.SaveTokens, updatedSettings.SaveTokens);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_SaveTokensProvided_ReplacesCurrentValue(bool saveTokens)
    {
        // Arrange
        var currentSettings = new AzureADSettings { SaveTokens = !saveTokens };
        var step = new JsonObject
        {
            ["name"] = nameof(AzureADSettings),
            ["SaveTokens"] = saveTokens,
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal(saveTokens, settings.SaveTokens);
    }

    [Fact]
    public async Task ExecuteAsync_SaveTokensOmitted_KeepsCurrentValue()
    {
        // Arrange
        var currentSettings = new AzureADSettings { SaveTokens = true };
        var step = new JsonObject
        {
            ["name"] = nameof(AzureADSettings),
            ["AppId"] = "my_app",
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal("my_app", settings.AppId);
        Assert.True(settings.SaveTokens);
    }

    private static async Task<AzureADSettings> ExecuteStepAsync(JsonObject step, AzureADSettings currentSettings = null)
    {
        var site = new SiteSettings();
        site.Put(currentSettings ?? new AzureADSettings());

        var siteService = new Mock<ISiteService>();
        siteService
            .Setup(m => m.LoadSiteSettingsAsync())
            .ReturnsAsync(site);

        // Use the actual service, since it copies the properties to the site settings.
        var azureADService = new AzureADService(siteService.Object, Mock.Of<IStringLocalizer<AzureADService>>());

        await new AzureADSettingsStep(azureADService).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = step["name"].GetValue<string>(),
            Step = step,
        });

        siteService.Verify(m => m.UpdateSiteSettingsAsync(site), Times.Once);

        return await azureADService.LoadSettingsAsync();
    }
}
