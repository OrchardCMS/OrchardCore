using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId.Configuration;
using OrchardCore.OpenId.Recipes;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public class OpenIdClientPushedAuthorizationTests
{
    [Theory]
    [InlineData(null, OpenIdPushedAuthorizationBehavior.UseIfAvailable)]
    [InlineData("UseIfAvailable", OpenIdPushedAuthorizationBehavior.UseIfAvailable)]
    [InlineData("Disable", OpenIdPushedAuthorizationBehavior.Disable)]
    [InlineData("Require", OpenIdPushedAuthorizationBehavior.Require)]
    public async Task OpenIdClientSettingsStep_SetsPushedAuthorizationBehavior(string stepValue, OpenIdPushedAuthorizationBehavior expected)
    {
        // Arrange
        var settings = new OpenIdClientSettings
        {
            // Start from a value the step must overwrite, or reset to the default when the property is omitted.
            PushedAuthorizationBehavior = OpenIdPushedAuthorizationBehavior.Require,
        };

        OpenIdClientSettings updatedSettings = null;

        var clientService = new Mock<IOpenIdClientService>();
        clientService
            .Setup(m => m.LoadSettingsAsync())
            .ReturnsAsync(settings);

        clientService
            .Setup(m => m.UpdateSettingsAsync(It.IsAny<OpenIdClientSettings>()))
            .Callback<OpenIdClientSettings>(value => updatedSettings = value)
            .Returns(Task.CompletedTask);

        var step = new JsonObject
        {
            ["name"] = nameof(OpenIdClientSettings),
            [nameof(OpenIdClientSettings.Scopes)] = string.Empty,
        };

        if (stepValue is not null)
        {
            step[nameof(OpenIdClientSettings.PushedAuthorizationBehavior)] = stepValue;
        }

        var recipeContext = new RecipeExecutionContext
        {
            RecipeDescriptor = new RecipeDescriptor(),
            Name = nameof(OpenIdClientSettings),
            Step = step,
        };

        // Act
        await new OpenIdClientSettingsStep(clientService.Object).ExecuteAsync(recipeContext);

        // Assert
        Assert.NotNull(updatedSettings);
        Assert.Equal(expected, updatedSettings.PushedAuthorizationBehavior);
    }

    [Theory]
    [InlineData(OpenIdPushedAuthorizationBehavior.UseIfAvailable, PushedAuthorizationBehavior.UseIfAvailable)]
    [InlineData(OpenIdPushedAuthorizationBehavior.Disable, PushedAuthorizationBehavior.Disable)]
    [InlineData(OpenIdPushedAuthorizationBehavior.Require, PushedAuthorizationBehavior.Require)]
    public void OpenIdClientConfiguration_BindsPushedAuthorizationBehavior(OpenIdPushedAuthorizationBehavior behavior, PushedAuthorizationBehavior expected)
    {
        var options = ConfigureOptions(behavior);

        Assert.Equal(expected, options.PushedAuthorizationBehavior);
    }

    [Fact]
    public void OpenIdClientSettings_DefaultsToUseIfAvailable()
    {
        Assert.Equal(OpenIdPushedAuthorizationBehavior.UseIfAvailable, new OpenIdClientSettings().PushedAuthorizationBehavior);
    }

    private static OpenIdConnectOptions ConfigureOptions(OpenIdPushedAuthorizationBehavior behavior)
    {
        var settings = new OpenIdClientSettings
        {
            DisplayName = "Identity provider",
            Authority = new Uri("https://identity.example.com/", UriKind.Absolute),
            ClientId = "orchard",
            ResponseType = "code",
            ResponseMode = "form_post",
            PushedAuthorizationBehavior = behavior,
        };

        var clientService = new Mock<IOpenIdClientService>();
        clientService
            .Setup(m => m.GetSettingsAsync())
            .ReturnsAsync(settings);

        clientService
            .Setup(m => m.ValidateSettingsAsync(It.IsAny<OpenIdClientSettings>()))
            .ReturnsAsync([]);

        var configuration = new OpenIdClientConfiguration(
            clientService.Object,
            new ServiceCollection().BuildServiceProvider(),
            new EphemeralDataProtectionProvider(),
            new ShellSettings(),
            NullLogger<OpenIdClientConfiguration>.Instance);

        var options = new OpenIdConnectOptions();
        configuration.Configure(OpenIdConnectDefaults.AuthenticationScheme, options);

        return options;
    }
}
