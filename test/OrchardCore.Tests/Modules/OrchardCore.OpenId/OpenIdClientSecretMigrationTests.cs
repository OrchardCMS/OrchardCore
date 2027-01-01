using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId.Configuration;
using OrchardCore.OpenId.Drivers;
using OrchardCore.OpenId.Services;
using OrchardCore.OpenId.Settings;
using OrchardCore.Secrets;
using Secret = OrchardCore.Secrets.Secret;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public class OpenIdClientSecretMigrationTests
{
    [Fact]
    public async Task Edit_ClientsWithoutProtectedSecret_ListsNothing()
    {
        var test = new DriverTest(new EphemeralDataProtectionProvider(),
            new OpenIdClientRegistration { Name = "Referenced", ClientSecret = "protected", ClientSecretSecretName = "Existing" },
            new OpenIdClientRegistration { Name = "Public" });

        Assert.Null(await test.EditAsync());
    }

    [Fact]
    public async Task Edit_ClientWithProtectedSecret_ListsIt()
    {
        var test = new DriverTest(new EphemeralDataProtectionProvider(),
            new OpenIdClientRegistration { Name = "Partner", ClientSecret = "protected" });

        Assert.NotNull(await test.EditAsync());
    }

    [Fact]
    public async Task Update_WhenSelected_MovesTheSecretOfThatClientOnly()
    {
        var provider = new EphemeralDataProtectionProvider();
        var protector = provider.CreateProtector(nameof(OpenIdClientConfiguration));
        var test = new DriverTest(provider,
            new OpenIdClientRegistration { Name = "Partner", ClientSecret = protector.Protect("partner-secret") },
            new OpenIdClientRegistration { Name = "Other", ClientSecret = protector.Protect("other-secret") });

        var migration = await test.UpdateAsync(selectedName: "Partner", secretName: "Moved");

        Assert.True(Assert.Single(migration.Results).Succeeded);
        var saved = Assert.Single(test.Saved);
        Assert.Equal("Partner", saved.Name);
        Assert.Equal("Moved", saved.ClientSecretSecretName);
        Assert.Null(saved.ClientSecret);
        test.SecretManager.Verify(m => m.SaveSecretAsync("Moved", It.Is<Secret>(s => s.Value is TextSecret && ((TextSecret)s.Value).Text == "partner-secret"), "Vault", It.IsAny<SecretSaveOptions>()), Times.Once);
        test.ShellReleaseManager.Verify(m => m.RequestRelease(), Times.Once);
    }

    private sealed class DriverTest
    {
        private readonly IDisplayDriver<SecretMigration> _driver;
        private readonly Dictionary<string, OpenIdClientRegistration> _registrations;

        public DriverTest(IDataProtectionProvider dataProtectionProvider, params OpenIdClientRegistration[] registrations)
        {
            _registrations = registrations.ToDictionary(registration => registration.Name);

            var registrationService = new Mock<IOpenIdClientRegistrationService>();
            registrationService.Setup(service => service.GetRegistrationsAsync()).ReturnsAsync(registrations);
            registrationService.Setup(service => service.LoadRegistrationAsync(It.IsAny<string>()))
                .ReturnsAsync((string name) => _registrations.TryGetValue(name, out var registration) ? registration : null);
            registrationService.Setup(service => service.UpdateRegistrationAsync(It.IsAny<OpenIdClientRegistration>()))
                .Callback<OpenIdClientRegistration>(Saved.Add)
                .Returns(Task.CompletedTask);

            SecretManager.Setup(m => m.GetSecretInfosAsync()).ReturnsAsync(
                [new SecretInfo { Name = "Existing", Store = "Vault", Type = typeof(TextSecret).FullName }]);

            var authorization = new Mock<IAuthorizationService>();
            authorization.Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
                .ReturnsAsync(AuthorizationResult.Success());

            var services = new ServiceCollection()
                .AddLocalization()
                .AddLogging()
                .AddSingleton(registrationService.Object)
                .AddSingleton(SecretManager.Object)
                .AddSingleton(ShellReleaseManager.Object)
                .AddSingleton(dataProtectionProvider)
                .AddSingleton(authorization.Object)
                .AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = new DefaultHttpContext() })
                .BuildServiceProvider();

            _driver = ActivatorUtilities.CreateInstance<OpenIdClientSecretMigrationDisplayDriver>(services);
        }

        public Mock<ISecretManager> SecretManager { get; } = new();

        public Mock<IShellReleaseManager> ShellReleaseManager { get; } = new();

        public List<OpenIdClientRegistration> Saved { get; } = [];

        public Task<IDisplayResult> EditAsync()
            => _driver.BuildEditorAsync(new SecretMigration(), new BuildEditorContext(new Shape(), string.Empty, false, string.Empty, null, null, null));

        public async Task<SecretMigration> UpdateAsync(string selectedName, string secretName)
        {
            var updater = new Mock<IUpdateModel>();
            updater.SetupGet(u => u.ModelState).Returns(new global::Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary());
            updater.Setup(u => u.TryUpdateModelAsync(It.IsAny<SecretMigrationItemViewModel>(), It.IsAny<string>()))
                .Callback<SecretMigrationItemViewModel, string>((model, prefix) =>
                {
                    // Each client binds its own item, whose prefix ends with its name.
                    model.Migrate = prefix.EndsWith("." + selectedName, StringComparison.Ordinal);
                    model.SecretName = secretName;
                })
                .ReturnsAsync(true);

            var migration = new SecretMigration { Store = "Vault" };
            await _driver.UpdateEditorAsync(migration, new UpdateEditorContext(new Shape(), string.Empty, false, string.Empty, null, null, updater.Object));

            // No client may change before every secret is saved.
            Assert.Empty(Saved);
            await migration.UpdateSettingsAsync();

            return migration;
        }
    }
}
