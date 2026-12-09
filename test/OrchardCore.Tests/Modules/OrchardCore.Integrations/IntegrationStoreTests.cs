using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrchardCore.Documents;
using OrchardCore.Entities;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.Services;
using OrchardCore.Modules.Manifest;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

public class IntegrationStoreTests
{
    private const string ProviderName = "Test.Provider";
    private const string ProtectorName = "Test.Protector";

    [Fact]
    public async Task SaveAsync_NewIntegration_IsReturnedByIdAndInAll()
    {
        var store = CreateStore();

        await store.SaveAsync(new Integration { Id = "a", Name = "A", ProviderName = ProviderName, IsEnabled = true });

        Assert.Equal("A", (await store.FindByIdAsync("a")).Name);
        Assert.Single(await store.GetAllAsync());
    }

    [Fact]
    public async Task DeleteAsync_ExistingIntegration_RemovesIt()
    {
        var store = CreateStore();

        await store.SaveAsync(new Integration { Id = "a", Name = "A", ProviderName = ProviderName });

        Assert.True(await store.DeleteAsync("a"));
        Assert.False(await store.DeleteAsync("a"));
        Assert.Null(await store.FindByIdAsync("a"));
    }

    [Fact]
    public async Task GetAllAsync_IntegrationsInConfiguration_AreReadOnlyAndMergedWithStoredOnes()
    {
        var store = CreateStore(new Dictionary<string, string>
        {
            ["Integrations:marketing:Name"] = "Marketing",
            ["Integrations:marketing:ProviderName"] = ProviderName,
        });

        await store.SaveAsync(new Integration { Id = "a", Name = "A", ProviderName = ProviderName });

        var all = await store.GetAllAsync();

        Assert.Equal(2, all.Count);

        var configured = await store.FindByIdAsync("marketing");
        Assert.True(configured.IsReadOnly);
        Assert.True(configured.IsEnabled);
        Assert.Equal("Marketing", configured.Name);
    }

    [Fact]
    public async Task SaveAsync_IntegrationInConfiguration_Throws()
    {
        var store = CreateStore(new Dictionary<string, string>
        {
            ["Integrations:marketing:ProviderName"] = ProviderName,
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.SaveAsync(new Integration { Id = "marketing", ProviderName = ProviderName }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.DeleteAsync("marketing"));
    }

    [Fact]
    public void GetIntegrations_Configuration_ConvertsValuesAndProtectsCredentials()
    {
        var dataProtectionProvider = new EphemeralDataProtectionProvider();
        var reader = CreateReader(new Dictionary<string, string>
        {
            ["Integrations:marketing:ProviderName"] = ProviderName,
            ["Integrations:marketing:IsEnabled"] = "false",
            ["Integrations:marketing:Properties:TestSettings:Host"] = "smtp.example.com",
            ["Integrations:marketing:Properties:TestSettings:Port"] = "587",
            ["Integrations:marketing:Properties:TestSettings:RequireCredentials"] = "true",
            ["Integrations:marketing:Properties:TestSettings:Password"] = "clear-text",
            ["Integrations:incomplete:Name"] = "No provider",
        }, dataProtectionProvider);

        var integration = Assert.Single(reader.GetIntegrations().Values);

        // An integration without a name is named after its identifier.
        Assert.Equal("marketing", integration.Name);
        Assert.False(integration.IsEnabled);

        var settings = integration.GetOrCreate<TestSettings>();
        Assert.Equal("smtp.example.com", settings.Host);
        Assert.Equal(587, settings.Port);
        Assert.True(settings.RequireCredentials);
        Assert.NotEqual("clear-text", settings.Password);
        Assert.Equal("clear-text", dataProtectionProvider.CreateProtector(ProtectorName).Unprotect(settings.Password));
    }

    [Fact]
    public void GetIntegrations_IndexedValuesAndBooleanCredential_AreReadAsArraysAndStrings()
    {
        var dataProtectionProvider = new EphemeralDataProtectionProvider();
        var reader = CreateReader(new Dictionary<string, string>
        {
            ["Integrations:marketing:ProviderName"] = ProviderName,
            ["Integrations:marketing:Properties:TestSettings:Hosts:0"] = "smtp1.example.com",
            ["Integrations:marketing:Properties:TestSettings:Hosts:1"] = "smtp2.example.com",
            ["Integrations:marketing:Properties:TestSettings:Password"] = "true",
        }, dataProtectionProvider);

        var settings = Assert.Single(reader.GetIntegrations().Values).GetOrCreate<TestSettings>();

        Assert.Equal(["smtp1.example.com", "smtp2.example.com"], settings.Hosts);
        Assert.Equal("true", dataProtectionProvider.CreateProtector(ProtectorName).Unprotect(settings.Password));
    }

    [Fact]
    public async Task GetAllAsync_SingleInstanceProviderInTheConfiguration_KeepsTheFirstIntegration()
    {
        var provider = IntegrationProviderManagerTests.CreateFeature(
            "Test.Single",
            new IntegrationProviderAttribute { Id = "Test.Single", Name = "Single", IntegrationTypes = ["Email"] });

        var store = CreateStore(
            new Dictionary<string, string>
            {
                ["Integrations:first:ProviderName"] = "Test.Single",
                ["Integrations:second:ProviderName"] = "Test.Single",
                ["Integrations:other:ProviderName"] = ProviderName,
            },
            [provider]);

        var integrations = await store.GetAllAsync();

        Assert.Equal(["first", "other"], integrations.Select(integration => integration.Id).Order());
    }

    internal static DefaultIntegrationStore CreateStore(IDictionary<string, string> configuration = null, IFeatureInfo[] features = null)
        => new(new FakeDocumentManager(), CreateReader(configuration ?? new Dictionary<string, string>(), new EphemeralDataProtectionProvider(), features));

    private static IntegrationConfigurationReader CreateReader(IDictionary<string, string> values, IDataProtectionProvider dataProtectionProvider, IFeatureInfo[] features = null)
    {
        var shellConfiguration = new ShellConfiguration(new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build());

        var credentialOptions = new IntegrationCredentialOptions();
        credentialOptions.Credentials.Add(new IntegrationCredential
        {
            ProviderName = ProviderName,
            SettingsName = nameof(TestSettings),
            ValueProperty = nameof(TestSettings.Password),
            SecretNameProperty = nameof(TestSettings.PasswordSecretName),
            ProtectorName = ProtectorName,
        });

        var extensionManager = new Mock<IExtensionManager>();
        extensionManager.Setup(m => m.GetFeatures()).Returns(features ?? []);

        return new IntegrationConfigurationReader(
            shellConfiguration,
            dataProtectionProvider,
            Options.Create(credentialOptions),
            extensionManager.Object,
            NullLogger<IntegrationConfigurationReader>.Instance);
    }

    public sealed class TestSettings
    {
        public string Host { get; set; }

        public int Port { get; set; }

        public bool RequireCredentials { get; set; }

        public string Password { get; set; }

        public string PasswordSecretName { get; set; }

        public string[] Hosts { get; set; }
    }

    private sealed class FakeDocumentManager : IDocumentManager<IntegrationsDocument>
    {
        private IntegrationsDocument _document = new();

        public Task<IntegrationsDocument> GetOrCreateMutableAsync(Func<Task<IntegrationsDocument>> factoryAsync = null)
            => Task.FromResult(new IntegrationsDocument
            {
                Integrations = new Dictionary<string, Integration>(_document.Integrations),
            });

        public Task<IntegrationsDocument> GetOrCreateImmutableAsync(Func<Task<IntegrationsDocument>> factoryAsync = null)
            => Task.FromResult(_document);

        public Task UpdateAsync(IntegrationsDocument document, Func<IntegrationsDocument, Task> afterUpdateAsync = null)
        {
            _document = document;

            return Task.CompletedTask;
        }
    }
}
