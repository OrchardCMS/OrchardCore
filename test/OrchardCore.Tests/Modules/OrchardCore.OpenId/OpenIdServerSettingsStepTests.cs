using System.Text.Json.Nodes;
using OrchardCore.OpenId.Recipes;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public class OpenIdServerSettingsStepTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_FlatOrNestedSettings_UpdatesSettings(bool nested)
    {
        // Arrange
        var values = new JsonObject
        {
            ["AccessTokenFormat"] = "JsonWebToken",
            ["Authority"] = "https://www.orchardproject.net",
            ["EnableTokenEndpoint"] = true,
            ["AllowClientCredentialsFlow"] = true,
            ["RequireProofKeyForCodeExchange"] = true,
        };

        var step = nested ? new JsonObject { [nameof(OpenIdServerSettings)] = values } : values;
        step["name"] = nameof(OpenIdServerSettings);

        var settings = new OpenIdServerSettings();
        var openIdServerService = new Mock<IOpenIdServerService>();
        openIdServerService
            .Setup(m => m.LoadSettingsAsync())
            .ReturnsAsync(settings);

        // Act
        await new OpenIdServerSettingsStep(openIdServerService.Object).ExecuteAsync(new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = nameof(OpenIdServerSettings),
            Step = step,
        });

        // Assert
        openIdServerService.Verify(m => m.UpdateSettingsAsync(settings), Times.Once);
        Assert.Equal(OpenIdServerSettings.TokenFormat.JsonWebToken, settings.AccessTokenFormat);
        Assert.Equal(new Uri("https://www.orchardproject.net"), settings.Authority);
        Assert.Equal("/connect/token", settings.TokenEndpointPath);
        Assert.False(settings.AuthorizationEndpointPath.HasValue);
        Assert.True(settings.AllowClientCredentialsFlow);
        Assert.False(settings.AllowPasswordFlow);
        Assert.True(settings.RequireProofKeyForCodeExchange);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task OpenIdServerSettingsStep_SetsRequireEndSessionConfirmation(bool? stepValue, bool expected)
    {
        // Arrange
        var settings = new OpenIdServerSettings
        {
            // Start from the opposite value to ensure the step always writes the flag.
            RequireEndSessionConfirmation = !expected,
        };

        OpenIdServerSettings updatedSettings = null;

        var openIdServerService = new Mock<IOpenIdServerService>();
        openIdServerService
            .Setup(m => m.LoadSettingsAsync())
            .ReturnsAsync(settings);

        openIdServerService
            .Setup(m => m.UpdateSettingsAsync(It.IsAny<OpenIdServerSettings>()))
            .Callback<OpenIdServerSettings>(value => updatedSettings = value)
            .Returns(Task.CompletedTask);

        var step = new JsonObject
        {
            ["name"] = nameof(OpenIdServerSettings),
        };

        if (stepValue is not null)
        {
            step[nameof(OpenIdServerSettings.RequireEndSessionConfirmation)] = stepValue.Value;
        }

        var recipeContext = new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = nameof(OpenIdServerSettings),
            Step = step,
        };

        // Act
        await new OpenIdServerSettingsStep(openIdServerService.Object).ExecuteAsync(recipeContext);

        // Assert
        Assert.NotNull(updatedSettings);
        Assert.Equal(expected, updatedSettings.RequireEndSessionConfirmation);
    }
}
