using System.Text.Json.Nodes;
using OpenIddict.Abstractions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OpenIddict.Client;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId;
using OrchardCore.OpenId.Configuration;
using OrchardCore.OpenId.Recipes;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Recipes.Models;
using static OpenIddict.Client.OpenIddictClientEvents;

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
        var existing = new OpenIdClientRegistration
        {
            Name = OpenIdConstants.Client.DefaultProviderName,

            // Start from a value the step must overwrite, or reset to the default when the property is omitted.
            PushedAuthorizationBehavior = OpenIdPushedAuthorizationBehavior.Require,
        };

        OpenIdClientSettings updatedSettings = null;

        var registrationService = new Mock<IOpenIdClientRegistrationService>();
        registrationService
            .Setup(m => m.GetRegistrationAsync(OpenIdConstants.Client.DefaultProviderName))
            .ReturnsAsync(existing);

        registrationService
            .Setup(m => m.ValidateRegistrationAsync(It.IsAny<OpenIdClientRegistration>(), It.IsAny<string>()))
            .ReturnsAsync(System.Collections.Immutable.ImmutableArray<System.ComponentModel.DataAnnotations.ValidationResult>.Empty);

        registrationService
            .Setup(m => m.UpdateRegistrationAsync(It.IsAny<OpenIdClientRegistration>()))
            .Callback<OpenIdClientRegistration>(value => updatedSettings = value)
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
        await new OpenIdClientSettingsStep(
            registrationService.Object,
            new EphemeralDataProtectionProvider(),
            Mock.Of<IShellReleaseManager>(),
            new StringLocalizer<OpenIdClientSettingsStep>(new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance)))
            .ExecuteAsync(recipeContext);

        // Assert
        Assert.NotNull(updatedSettings);
        Assert.Equal(expected, updatedSettings.PushedAuthorizationBehavior);
    }

    [Theory]
    [InlineData(OpenIdPushedAuthorizationBehavior.UseIfAvailable, false)]
    [InlineData(OpenIdPushedAuthorizationBehavior.Disable, true)]
    [InlineData(OpenIdPushedAuthorizationBehavior.Require, false)]
    public void OpenIdClientConfiguration_BindsPushedAuthorizationBehavior(OpenIdPushedAuthorizationBehavior behavior, bool disabled)
    {
        var registration = Assert.Single(ConfigureOptions(behavior).Registrations);

        Assert.Equal(disabled, registration.DisablePushedAuthorizationRequests);
    }

    [Theory]
    [InlineData(OpenIdPushedAuthorizationBehavior.UseIfAvailable, false, false)]
    [InlineData(OpenIdPushedAuthorizationBehavior.Disable, false, false)]
    [InlineData(OpenIdPushedAuthorizationBehavior.Require, true, false)]
    [InlineData(OpenIdPushedAuthorizationBehavior.Require, false, true)]
    public async Task OpenIdClientChallenge_PushedAuthorizationBehavior_FailsWhenRequiredEndpointIsMissing(
        OpenIdPushedAuthorizationBehavior behavior,
        bool hasEndpoint,
        bool fails)
    {
        // Arrange
        var options = ConfigureOptions(behavior);
        var descriptor = Assert.Single(options.Handlers, x => x.ServiceDescriptor.ServiceType.Assembly == typeof(OpenIdClientConfiguration).Assembly).ServiceDescriptor;

        var services = new ServiceCollection();
        services.Add(descriptor);
        await using var serviceProvider = services.BuildServiceProvider();

        var handler = (IOpenIddictClientHandler<ProcessChallengeContext>)serviceProvider.GetRequiredService(descriptor.ServiceType);

        var context = new ProcessChallengeContext(new OpenIddictClientTransaction
        {
            Configuration = new OpenIddictConfiguration
            {
                PushedAuthorizationEndpoint = hasEndpoint ? new Uri("https://identity.example.com/par") : null,
            },
            Logger = NullLogger.Instance,
            Options = options,
            Registration = Assert.Single(options.Registrations),
        });

        // Act
        var exception = await Record.ExceptionAsync(() => handler.HandleAsync(context).AsTask());

        // Assert
        if (fails)
        {
            Assert.IsType<InvalidOperationException>(exception);
        }
        else
        {
            Assert.Null(exception);
        }
    }

    [Fact]
    public void OpenIdClientSettings_DefaultsToUseIfAvailable()
    {
        Assert.Equal(OpenIdPushedAuthorizationBehavior.UseIfAvailable, new OpenIdClientSettings().PushedAuthorizationBehavior);
    }

    private static OpenIddictClientOptions ConfigureOptions(OpenIdPushedAuthorizationBehavior behavior)
    {
        var settings = new OpenIdClientRegistration
        {
            Name = OpenIdConstants.Client.DefaultProviderName,
            DisplayName = "Identity provider",
            Authority = new Uri("https://identity.example.com/", UriKind.Absolute),
            ClientId = "orchard",
            ResponseType = "code",
            ResponseMode = "form_post",
            PushedAuthorizationBehavior = behavior,
        };

        var registrationService = new Mock<IOpenIdClientRegistrationService>();
        registrationService
            .Setup(m => m.GetRegistrationsAsync())
            .ReturnsAsync([settings]);

        var clientService = new Mock<IOpenIdClientService>();
        clientService
            .Setup(m => m.ValidateSettingsAsync(It.IsAny<OpenIdClientSettings>()))
            .ReturnsAsync([]);

        var serviceProvider = new ServiceCollection().BuildServiceProvider();

        var factory = new OpenIdClientRegistrationFactory(
            serviceProvider,
            new EphemeralDataProtectionProvider(),
            NullLogger<OpenIdClientRegistrationFactory>.Instance);

        var provider = new StoredOpenIdClientRegistrationProvider(
            registrationService.Object,
            clientService.Object,
            factory,
            NullLogger<StoredOpenIdClientRegistrationProvider>.Instance);

        var resolver = new OpenIdClientRegistrationResolver(
            [provider],
            NullLogger<OpenIdClientRegistrationResolver>.Instance);

        var configuration = new OpenIdClientConfiguration(resolver, serviceProvider);

        var options = new OpenIddictClientOptions();
        configuration.Configure(options);

        return options;
    }
}
