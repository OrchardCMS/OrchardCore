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
    [InlineData(null, null)]
    [InlineData("UseIfAvailable", PushedAuthorizationBehavior.UseIfAvailable)]
    [InlineData("Disable", PushedAuthorizationBehavior.Disable)]
    [InlineData("Require", PushedAuthorizationBehavior.Require)]
    public async Task OpenIdClientSettingsStep_SetsPushedAuthorizationBehavior(string stepValue, PushedAuthorizationBehavior? expected)
    {
        // Arrange
        var settings = new OpenIdClientSettings
        {
            // Start from a value the step must overwrite, or clear when the property is omitted.
            PushedAuthorizationBehavior = PushedAuthorizationBehavior.Require,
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
    [InlineData(PushedAuthorizationBehavior.UseIfAvailable)]
    [InlineData(PushedAuthorizationBehavior.Disable)]
    [InlineData(PushedAuthorizationBehavior.Require)]
    public void OpenIdClientConfiguration_BindsPushedAuthorizationBehavior(PushedAuthorizationBehavior behavior)
    {
        var options = ConfigureOptions(behavior);

        Assert.Equal(behavior, options.PushedAuthorizationBehavior);
    }

    [Fact]
    public void OpenIdClientConfiguration_KeepsDefaultPushedAuthorizationBehaviorWhenNotSet()
    {
        var defaultBehavior = new OpenIdConnectOptions().PushedAuthorizationBehavior;

        var options = ConfigureOptions(behavior: null);

        Assert.Equal(defaultBehavior, options.PushedAuthorizationBehavior);
    }

    private static OpenIdConnectOptions ConfigureOptions(PushedAuthorizationBehavior? behavior)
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
