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
            ["AppSecretSecretName"] = "my_secret_name",
            ["CallbackPath"] = "/signin-account",
            ["SaveTokens"] = true,
        };

        var step = nested ? new JsonObject { [nameof(MicrosoftAccountSettings)] = values } : values;
        step["name"] = nameof(MicrosoftAccountSettings);

        // Act
        var settings = await ExecuteStepAsync(step);

        // Assert
        Assert.Equal("my_app", settings.AppId);
        Assert.Equal("my_protected_secret", settings.AppSecret);
        Assert.Equal("my_secret_name", settings.AppSecretSecretName);
        Assert.Equal("/signin-account", settings.CallbackPath);
        Assert.True(settings.SaveTokens);
    }

    [Fact]
    public async Task ExecuteAsync_ExportedDeploymentStep_RestoresSettings()
    {
        // Arrange
        var settings = new MicrosoftAccountSettings
        {
            AppId = "my_app",
            AppSecret = "my_protected_secret",
            AppSecretSecretName = "my_secret_name",
            CallbackPath = "/signin-account",
            SaveTokens = true,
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
        Assert.Equal(settings.AppSecretSecretName, updatedSettings.AppSecretSecretName);
        Assert.Equal(settings.CallbackPath, updatedSettings.CallbackPath);
        Assert.Equal(settings.SaveTokens, updatedSettings.SaveTokens);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_SaveTokensProvided_ReplacesCurrentValue(bool saveTokens)
    {
        // Arrange
        var currentSettings = new MicrosoftAccountSettings { SaveTokens = !saveTokens };
        var step = new JsonObject
        {
            ["name"] = nameof(MicrosoftAccountSettings),
            ["SaveTokens"] = saveTokens,
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal(saveTokens, settings.SaveTokens);
    }

    [Theory]
    [InlineData("other_secret_name")]
    [InlineData("")]
    public async Task ExecuteAsync_AppSecretSecretNameProvided_ReplacesCurrentValue(string secretName)
    {
        // Arrange
        var currentSettings = new MicrosoftAccountSettings { AppSecretSecretName = "my_secret_name" };
        var step = new JsonObject
        {
            ["name"] = nameof(MicrosoftAccountSettings),
            ["AppSecretSecretName"] = secretName,
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal(secretName, settings.AppSecretSecretName);
    }

    [Fact]
    public async Task ExecuteAsync_SaveTokensAndAppSecretSecretNameOmitted_KeepsCurrentValues()
    {
        // Arrange
        var currentSettings = new MicrosoftAccountSettings
        {
            AppSecretSecretName = "my_secret_name",
            SaveTokens = true,
        };

        var step = new JsonObject
        {
            ["name"] = nameof(MicrosoftAccountSettings),
            ["AppId"] = "my_app",
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal("my_app", settings.AppId);
        Assert.Equal("my_secret_name", settings.AppSecretSecretName);
        Assert.True(settings.SaveTokens);
    }

    private static async Task<MicrosoftAccountSettings> ExecuteStepAsync(JsonObject step, MicrosoftAccountSettings currentSettings = null)
    {
        var site = new SiteSettings();
        site.Put(currentSettings ?? new MicrosoftAccountSettings());

        var siteService = new Mock<ISiteService>();
        siteService
            .Setup(m => m.LoadSiteSettingsAsync())
            .ReturnsAsync(site);

        // Use the actual service, since it copies the properties to the site settings.
        var microsoftAccountService = new MicrosoftAccountService(siteService.Object, Mock.Of<IStringLocalizer<MicrosoftAccountService>>());

        await new MicrosoftAccountSettingsStep(microsoftAccountService).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = step["name"].GetValue<string>(),
            Step = step,
        });

        siteService.Verify(m => m.UpdateSiteSettingsAsync(site), Times.Once);

        return await microsoftAccountService.LoadSettingsAsync();
    }
}
