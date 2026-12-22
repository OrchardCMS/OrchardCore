using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId;
using OrchardCore.OpenId.Configuration;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Settings;

namespace OrchardCore.Tests.Apis.RemoteManagement;

public class OpenIdSettingsSectionTests
{
    private readonly Mock<IOpenIdClientService> _service = new();
    private readonly EphemeralDataProtectionProvider _protection = new();
    private OpenIdClientSettings _settings = new()
    {
        Authority = new Uri("https://login.example.com"),
        ClientId = "client",
    };

    [Theory]
    [InlineData(true, "https://other.example.com", null, false)]
    [InlineData(true, "https://other.example.com", "new-secret", true)]
    [InlineData(true, "https://login.example.com", null, true)]
    [InlineData(false, "https://other.example.com", null, true)]
    public async Task UpdateAsync_AuthorityChanges_RequiresTheStoredSecretAgain(bool hasSecret, string authority, string clientSecret, bool accepted)
    {
        if (hasSecret)
        {
            _settings.ClientSecret = OpenIdClientSecretEditor.Protect(_protection, null, "stored-secret");
        }

        var stored = _settings.ClientSecret;
        var values = new JsonObject { ["authority"] = authority, ["displayName"] = "Changed" };
        if (clientSecret is not null)
        {
            values["clientSecret"] = clientSecret;
        }

        var result = await CreateProvider().UpdateAsync(values);

        Assert.Equal(!accepted, result.Errors.ContainsKey("clientSecret"));
        Assert.Equal(accepted, result.Changed);
        Assert.Equal(accepted ? "Changed" : null, _settings.DisplayName);
        if (clientSecret is null)
        {
            Assert.Equal(stored, _settings.ClientSecret);
        }
    }

    [Fact]
    public async Task UpdateAsync_AuthorityChangesAndSecretIsCleared_IsAccepted()
    {
        _settings.ClientSecret = OpenIdClientSecretEditor.Protect(_protection, null, "stored-secret");

        var result = await CreateProvider().UpdateAsync(new JsonObject { ["authority"] = "https://other.example.com", ["clientSecret"] = null });

        Assert.True(result.Changed);
        Assert.True(string.IsNullOrEmpty(_settings.ClientSecret));
    }

    private ISiteSettingsSectionProvider CreateProvider()
    {
        _service.Setup(service => service.GetSettingsAsync()).ReturnsAsync(() => _settings);
        _service.Setup(service => service.UpdateSettingsAsync(It.IsAny<OpenIdClientSettings>()))
            .Callback((OpenIdClientSettings settings) => _settings = settings)
            .Returns(Task.CompletedTask);
        _service.Setup(service => service.ValidateSettingsAsync(It.IsAny<OpenIdClientSettings>())).ReturnsAsync([]);

        var services = new ServiceCollection()
            .AddSingleton(_service.Object)
            .AddSingleton(Mock.Of<IShellReleaseManager>())
            .AddSingleton<IDataProtectionProvider>(_protection);
        new OpenIdClientManagementStartup().ConfigureServices(services);

        return services.BuildServiceProvider().GetServices<ISiteSettingsSectionProvider>().Single(provider => provider.Descriptor.Name == "openid-client");
    }
}
