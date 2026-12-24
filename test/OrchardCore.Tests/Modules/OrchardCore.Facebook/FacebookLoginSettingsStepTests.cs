using System.Text.Json.Nodes;
using OrchardCore.Entities;
using OrchardCore.Facebook.Login.Recipes;
using OrchardCore.Facebook.Login.Services;
using OrchardCore.Facebook.Login.Settings;
using OrchardCore.Recipes.Models;
using OrchardCore.Settings;

namespace OrchardCore.Tests.Modules.OrchardCore.Facebook;

public class FacebookLoginSettingsStepTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_SaveTokensProvided_ReplacesCurrentValue(bool saveTokens)
    {
        // Arrange
        var currentSettings = new FacebookLoginSettings { SaveTokens = !saveTokens };
        var step = new JsonObject
        {
            ["name"] = "FacebookLoginSettings",
            ["CallbackPath"] = "/signin-custom",
            ["SaveTokens"] = saveTokens,
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal("/signin-custom", settings.CallbackPath);
        Assert.Equal(saveTokens, settings.SaveTokens);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_SaveTokensOmitted_KeepsCurrentValue(bool saveTokens)
    {
        // Arrange
        var currentSettings = new FacebookLoginSettings { SaveTokens = saveTokens };
        var step = new JsonObject
        {
            ["name"] = "FacebookLoginSettings",
            ["CallbackPath"] = "/signin-custom",
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal("/signin-custom", settings.CallbackPath);
        Assert.Equal(saveTokens, settings.SaveTokens);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_SaveTokensNull_KeepsCurrentValue(bool saveTokens)
    {
        // Arrange
        var currentSettings = new FacebookLoginSettings { SaveTokens = saveTokens };
        var step = new JsonObject
        {
            ["name"] = "FacebookLoginSettings",
            ["CallbackPath"] = "/signin-custom",
            ["SaveTokens"] = null,
        };

        // Act
        var settings = await ExecuteStepAsync(step, currentSettings);

        // Assert
        Assert.Equal("/signin-custom", settings.CallbackPath);
        Assert.Equal(saveTokens, settings.SaveTokens);
    }

    private static async Task<FacebookLoginSettings> ExecuteStepAsync(JsonObject step, FacebookLoginSettings currentSettings)
    {
        var site = new SiteSettings();
        site.Put(currentSettings);

        var siteService = new Mock<ISiteService>();
        siteService
            .Setup(m => m.GetSiteSettingsAsync())
            .ReturnsAsync(site);
        siteService
            .Setup(m => m.LoadSiteSettingsAsync())
            .ReturnsAsync(site);

        // Use the actual service, to cover what is saved in the site settings.
        var loginService = new FacebookLoginService(siteService.Object);

        await new FacebookLoginSettingsStep(loginService).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = step["name"].GetValue<string>(),
            Step = step,
        });

        return await loginService.GetSettingsAsync();
    }
}
