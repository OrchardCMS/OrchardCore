using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using OrchardCore.Deployment;
using OrchardCore.Entities;
using OrchardCore.Facebook.Deployment;
using OrchardCore.Facebook.Recipes;
using OrchardCore.Facebook.Services;
using OrchardCore.Facebook.Settings;
using OrchardCore.Recipes.Models;
using OrchardCore.Settings;
using OrchardCore.Tests.Stubs;

namespace OrchardCore.Tests.Modules.OrchardCore.Facebook;

public class FacebookSettingsStepTests
{
    [Fact]
    public async Task ExecuteAsync_ExportedDeploymentStep_RestoresSettings()
    {
        // Arrange
        var settings = new FacebookSettings
        {
            AppId = "my_app",
            AppSecret = "my_protected_secret",
            AppSecretSecretName = "my_secret_name",
            FBInit = true,
            FBInitParams = "status: false",
            SdkJs = "sdk/debug.js",
            Version = "v20.0",
        };

        var site = new SiteSettings();
        site.Put(settings);

        var fileBuilder = new MemoryFileBuilder();
        var result = new DeploymentPlanResult(fileBuilder, new RecipeDescriptor());

        await new FacebookLoginDeploymentSource(CreateFacebookService(site))
            .ProcessDeploymentStepAsync(new FacebookLoginDeploymentStep(), result);
        await result.FinalizeAsync();

        var recipe = JsonNode.Parse(fileBuilder.GetFileContents("Recipe.json", Encoding.UTF8));

        // Act
        var updatedSettings = await ExecuteStepAsync((JsonObject)recipe["steps"][0]);

        // Assert
        Assert.Equal(settings.AppId, updatedSettings.AppId);
        Assert.Equal(settings.AppSecret, updatedSettings.AppSecret);
        Assert.Equal(settings.AppSecretSecretName, updatedSettings.AppSecretSecretName);
        Assert.Equal(settings.FBInit, updatedSettings.FBInit);
        Assert.Equal(settings.FBInitParams, updatedSettings.FBInitParams);
        Assert.Equal(settings.SdkJs, updatedSettings.SdkJs);
        Assert.Equal(settings.Version, updatedSettings.Version);
    }

    [Theory]
    [InlineData("other_secret_name")]
    [InlineData("")]
    public async Task ExecuteAsync_AppSecretSecretNameProvided_ReplacesCurrentValue(string secretName)
    {
        // Arrange
        var currentSettings = new FacebookSettings { AppSecretSecretName = "my_secret_name" };
        var step = new JsonObject
        {
            ["name"] = "FacebookCoreSettings",
            ["AppSecretSecretName"] = secretName,
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal(secretName, settings.AppSecretSecretName);
    }

    [Fact]
    public async Task ExecuteAsync_AppSecretSecretNameOmitted_KeepsCurrentValue()
    {
        // Arrange
        var currentSettings = new FacebookSettings { AppSecretSecretName = "my_secret_name" };
        var step = new JsonObject
        {
            ["name"] = "FacebookCoreSettings",
            ["AppId"] = "my_app",
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal("my_app", settings.AppId);
        Assert.Equal("my_secret_name", settings.AppSecretSecretName);
    }

    [Fact]
    public async Task ExecuteAsync_VersionOmitted_UsesDefaultVersion()
    {
        // Arrange
        var step = new JsonObject
        {
            ["name"] = "FacebookCoreSettings",
            ["AppId"] = "my_app",
        };

        // Act
        var settings = await ExecuteStepAsync(step);

        // Assert
        Assert.Equal(new FacebookSettings().Version, settings.Version);
    }

    private static async Task<FacebookSettings> ExecuteStepAsync(JsonObject step, FacebookSettings currentSettings = null)
    {
        var site = new SiteSettings();
        site.Put(currentSettings ?? new FacebookSettings());

        // Use the actual service, to cover what is saved in the site settings.
        var facebookService = CreateFacebookService(site);

        await new FacebookSettingsStep(facebookService).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = step["name"].GetValue<string>(),
            Step = step,
        });

        return await facebookService.GetSettingsAsync();
    }

    private static FacebookService CreateFacebookService(SiteSettings site)
    {
        var siteService = new Mock<ISiteService>();
        siteService
            .Setup(m => m.GetSiteSettingsAsync())
            .ReturnsAsync(site);
        siteService
            .Setup(m => m.LoadSiteSettingsAsync())
            .ReturnsAsync(site);

        return new FacebookService(siteService.Object, Mock.Of<IStringLocalizer<FacebookService>>());
    }
}
