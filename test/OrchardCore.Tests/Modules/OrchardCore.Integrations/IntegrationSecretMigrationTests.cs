using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Entities;
using OrchardCore.Integrations;
using OrchardCore.Integrations.Drivers;
using OrchardCore.Integrations.Models;
using OrchardCore.Integrations.Services;
using OrchardCore.Secrets;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

public class IntegrationSecretMigrationTests
{
    private const string ProviderName = "Test.Provider";
    private const string ProtectorName = "Test.Protector";

    [Fact]
    public async Task Edit_ListsOnlyCredentialsKeptInSettings()
    {
        var test = new DriverTest();

        Assert.Null(await test.EditAsync());

        await test.AddIntegrationAsync("kept", new TestSettings { Password = test.Protect("credential") });
        await test.AddIntegrationAsync("referenced", new TestSettings { Password = test.Protect("credential"), PasswordSecretName = "Existing" });
        await test.AddIntegrationAsync("empty", new TestSettings());

        var result = Assert.IsType<global::OrchardCore.DisplayManagement.Views.CombinedResult>(await test.EditAsync());
        Assert.Single(result.GetResults());
    }

    [Fact]
    public async Task Update_WhenSelected_MovesTheCredentialToASecret()
    {
        var test = new DriverTest();

        await test.AddIntegrationAsync("kept", new TestSettings { Password = test.Protect("credential") });

        var migration = await test.UpdateAsync(migrate: true, "Moved");

        test.SecretManager.Verify(m => m.SaveSecretAsync(
            "Moved",
            It.Is<global::OrchardCore.Secrets.Secret>(secret => secret.Value is TextSecret && ((TextSecret)secret.Value).Text == "credential"),
            "Vault",
            It.IsAny<SecretSaveOptions>()), Times.Once);

        // The integration references the secret only once every selected credential is saved.
        Assert.NotNull((await test.Store.FindByIdAsync("kept")).GetOrCreate<TestSettings>().Password);

        await migration.UpdateSettingsAsync();

        var settings = (await test.Store.FindByIdAsync("kept")).GetOrCreate<TestSettings>();
        Assert.Equal("Moved", settings.PasswordSecretName);
        Assert.Null(settings.Password);
    }

    [Fact]
    public void Suggest_IntegrationName_ReplacesCharactersThatAreNotLettersOrDigits()
    {
        Assert.Equal("Smtp.Company-SMTP.Password", IntegrationSecretNames.Suggest("Smtp", "Company SMTP", "Password"));
        Assert.Equal("Smtp.Default.Password", IntegrationSecretNames.Suggest("Smtp", " ", "Password"));
    }

    public sealed class TestSettings
    {
        public string Password { get; set; }

        public string PasswordSecretName { get; set; }
    }

    private sealed class DriverTest
    {
        private readonly EphemeralDataProtectionProvider _dataProtectionProvider = new();
        private readonly IDisplayDriver<SecretMigration> _driver;
        private readonly IIntegrationManager _manager;

        public DriverTest()
        {
            SecretManager.Setup(m => m.GetSecretInfosAsync()).ReturnsAsync(
                [new SecretInfo { Name = "Existing", Store = "Vault", Type = typeof(TextSecret).FullName }]);

            var authorization = new Mock<IAuthorizationService>();
            authorization.Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
                .ReturnsAsync(AuthorizationResult.Success());

            var options = new IntegrationCredentialOptions();
            options.Credentials.Add(new IntegrationCredential
            {
                ProviderName = ProviderName,
                SettingsName = nameof(TestSettings),
                ValueProperty = nameof(TestSettings.Password),
                SecretNameProperty = nameof(TestSettings.PasswordSecretName),
                ProtectorName = ProtectorName,
                SecretNamePrefix = "Test",
                DisplayName = new LocalizedString("Password", "Password"),
            });

            var localizer = new Mock<IStringLocalizer<IntegrationSecretMigrationDisplayDriver>>();
            localizer.Setup(s => s[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] _) => new LocalizedString(key, key));

            _manager = new DefaultIntegrationManager(Store, [], NullLogger<DefaultIntegrationManager>.Instance);

            _driver = new IntegrationSecretMigrationDisplayDriver(
                _manager,
                SecretManager.Object,
                _dataProtectionProvider,
                authorization.Object,
                new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
                Options.Create(options),
                localizer.Object);
        }

        public IntegrationManagerTests.InMemoryIntegrationStore Store { get; } = new();

        public Mock<ISecretManager> SecretManager { get; } = new();

        public string Protect(string value)
            => _dataProtectionProvider.CreateProtector(ProtectorName).Protect(value);

        public Task AddIntegrationAsync(string id, TestSettings settings)
        {
            var integration = new Integration { Id = id, Name = id, ProviderName = ProviderName, IsEnabled = true };
            integration.Put(settings);

            return Store.SaveAsync(integration);
        }

        public Task<global::OrchardCore.DisplayManagement.Views.IDisplayResult> EditAsync()
            => _driver.BuildEditorAsync(new SecretMigration(), new BuildEditorContext(new Shape(), string.Empty, false, string.Empty, null, null, null));

        public async Task<SecretMigration> UpdateAsync(bool migrate, string secretName)
        {
            var updater = new Mock<IUpdateModel>();
            updater.SetupGet(u => u.ModelState).Returns(new ModelStateDictionary());
            updater.Setup(u => u.TryUpdateModelAsync(It.IsAny<SecretMigrationItemViewModel>(), It.IsAny<string>()))
                .Callback<SecretMigrationItemViewModel, string>((model, prefix) =>
                {
                    model.Migrate = migrate;
                    model.SecretName = secretName;
                })
                .ReturnsAsync(true);

            var migration = new SecretMigration { Store = "Vault" };
            await _driver.UpdateEditorAsync(migration, new UpdateEditorContext(new Shape(), string.Empty, false, string.Empty, null, null, updater.Object));

            return migration;
        }
    }
}
