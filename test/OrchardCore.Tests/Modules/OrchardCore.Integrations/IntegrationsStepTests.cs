using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.Recipes;
using OrchardCore.Modules.Manifest;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

public class IntegrationsStepTests
{
    private const string SmtpProvider = "Test.Smtp";
    private const string TwilioProvider = "Test.Twilio";
    private const string ProtectorName = "Test.Protector";

    [Fact]
    public async Task Update_OtherProvider_ReportsAnErrorAndKeepsTheIntegration()
    {
        var (step, manager, _) = await CreateStepAsync();

        var context = await ExecuteAsync(step, new JsonObject
        {
            ["Name"] = "Notifications",
            ["ProviderName"] = TwilioProvider,
            ["Properties"] = new JsonObject { ["TwilioSettings"] = new JsonObject { ["PhoneNumber"] = "+12025550143" } },
        });

        Assert.Single(context.Errors);

        var integration = await manager.FindByNameAsync("Notifications");
        Assert.Equal(SmtpProvider, integration.ProviderName);
        Assert.Null(integration.Properties["TwilioSettings"]);
    }

    [Fact]
    public async Task Update_NameOfAnotherIntegration_ReportsAnErrorAndKeepsTheName()
    {
        var (step, manager, existing) = await CreateStepAsync();

        var other = await manager.NewAsync(SmtpProvider);
        other.Name = "Marketing";
        await manager.CreateAsync(other);

        var context = await ExecuteAsync(step, new JsonObject
        {
            ["Id"] = existing.Id,
            ["Name"] = "marketing",
            ["ProviderName"] = SmtpProvider,
        });

        Assert.Single(context.Errors);
        Assert.Equal("Notifications", (await manager.FindByIdAsync(existing.Id)).Name);
    }

    [Fact]
    public async Task Update_ClearTextCredential_IsProtected()
    {
        var (step, manager, existing) = await CreateStepAsync();

        var context = await ExecuteAsync(step, new JsonObject
        {
            ["Id"] = existing.Id,
            ["Properties"] = new JsonObject { ["TestSettings"] = new JsonObject { ["Password"] = "clear-text" } },
        });

        Assert.Empty(context.Errors);

        var password = (await manager.FindByIdAsync(existing.Id)).GetOrCreate<TestSettings>().Password;
        Assert.NotEqual("clear-text", password);
        Assert.Equal("clear-text", _dataProtectionProvider.CreateProtector(ProtectorName).Unprotect(password));
    }

    [Fact]
    public async Task Create_ProtectedCredential_IsKeptAsItIs()
    {
        var (step, manager, _) = await CreateStepAsync();

        var protectedValue = _dataProtectionProvider.CreateProtector(ProtectorName).Protect("exported");

        var context = await ExecuteAsync(step, new JsonObject
        {
            ["Name"] = "Imported",
            ["ProviderName"] = SmtpProvider,
            ["Properties"] = new JsonObject { ["TestSettings"] = new JsonObject { ["Password"] = protectedValue } },
        });

        Assert.Empty(context.Errors);
        Assert.Equal(protectedValue, (await manager.FindByNameAsync("Imported")).GetOrCreate<TestSettings>().Password);
    }

    [Fact]
    public async Task Create_SingleInstanceProviderWithAnIntegration_UpdatesTheIntegration()
    {
        var (step, manager, _) = await CreateStepAsync();

        var twilio = await manager.NewAsync(TwilioProvider);
        twilio.Name = "Twilio";
        await manager.CreateAsync(twilio);

        var context = await ExecuteAsync(step, new JsonObject
        {
            ["Name"] = "Other Twilio",
            ["ProviderName"] = TwilioProvider,
            ["IsEnabled"] = false,
        });

        Assert.Empty(context.Errors);

        var integration = Assert.Single(await manager.GetByProviderAsync(TwilioProvider));
        Assert.Equal(twilio.Id, integration.Id);
        Assert.Equal("Other Twilio", integration.Name);
        Assert.False(integration.IsEnabled);
    }

    [Fact]
    public async Task Create_MultipleInstanceProvider_AddsAnIntegration()
    {
        var (step, manager, _) = await CreateStepAsync();

        var context = await ExecuteAsync(step, new JsonObject
        {
            ["Name"] = "Marketing",
            ["ProviderName"] = SmtpProvider,
        });

        Assert.Empty(context.Errors);
        Assert.Equal(2, (await manager.GetByProviderAsync(SmtpProvider)).Count());
    }

    private readonly EphemeralDataProtectionProvider _dataProtectionProvider = new();

    private async Task<(IntegrationsStep Step, IIntegrationManager Manager, Integration Existing)> CreateStepAsync()
    {
        var (manager, _) = IntegrationManagerTests.CreateManager();

        var existing = await manager.NewAsync(SmtpProvider);
        existing.Name = "Notifications";
        await manager.CreateAsync(existing);

        var features = new[] { SmtpProvider, TwilioProvider }.Select(CreateProviderFeature).ToArray();

        var extensionManager = new Mock<IExtensionManager>();
        extensionManager.Setup(m => m.GetFeatures()).Returns(features);

        var shellFeaturesManager = new Mock<IShellFeaturesManager>();
        shellFeaturesManager.Setup(m => m.GetAvailableFeaturesAsync()).ReturnsAsync(features);

        var credentialOptions = new IntegrationCredentialOptions();
        credentialOptions.Credentials.Add(new IntegrationCredential
        {
            ProviderName = SmtpProvider,
            SettingsName = nameof(TestSettings),
            ValueProperty = nameof(TestSettings.Password),
            ProtectorName = ProtectorName,
        });

        var step = new IntegrationsStep(
            manager,
            extensionManager.Object,
            shellFeaturesManager.Object,
            _dataProtectionProvider,
            Options.Create(credentialOptions),
            new PassThroughStringLocalizer<IntegrationsStep>());

        return (step, manager, existing);
    }

    // The SMTP provider can have several integrations, the Twilio provider only one.
    private static IFeatureInfo CreateProviderFeature(string id)
        => IntegrationProviderManagerTests.CreateFeature(id, new IntegrationProviderAttribute
        {
            Id = id,
            Name = id,
            IntegrationTypes = ["Test"],
            AllowMultipleInstances = id == SmtpProvider,
        });

    private static async Task<RecipeExecutionContext> ExecuteAsync(IntegrationsStep step, JsonObject item)
    {
        var context = new RecipeExecutionContext
        {
            Name = IntegrationsStep.RecipeStepName,
            Step = new JsonObject
            {
                ["name"] = IntegrationsStep.RecipeStepName,
                [IntegrationsStep.RecipeStepName] = new JsonArray(item),
            },
        };

        await step.ExecuteAsync(context);

        return context;
    }

    public sealed class TestSettings
    {
        public string Password { get; set; }
    }
}
