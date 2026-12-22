using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Entities;
using OrchardCore.Integrations.Drivers;
using OrchardCore.Integrations.Models;
using OrchardCore.Secrets;

namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

public class IntegrationProviderDisplayDriverTests
{
    private const string TestProviderName = "Test.Provider";
    private const string ProtectorName = "Test.Protector";

    private readonly EphemeralDataProtectionProvider _dataProtectionProvider = new();

    [Fact]
    public async Task Update_IntegrationOfTheProvider_SavesTheSettingsAndProtectsTheCredential()
    {
        var driver = CreateDriver();
        var integration = new Integration { Id = "a", Name = "A", ProviderName = TestProviderName };

        await UpdateAsync(driver, integration, new TestViewModel
        {
            Host = "smtp.example.com",
            Password = new SecretInputViewModel { Value = "secret" },
        });

        Assert.Equal("Integration.TestSettings", driver.BoundPrefix);
        Assert.Equal(1, driver.EditCalls);

        var settings = integration.GetOrCreate<TestSettings>();
        Assert.Equal("smtp.example.com", settings.Host);
        Assert.Equal("secret", _dataProtectionProvider.CreateProtector(ProtectorName).Unprotect(settings.Password));
    }

    [Fact]
    public async Task Update_EmptyCredential_KeepsTheStoredOne()
    {
        var driver = CreateDriver();
        var integration = new Integration { Id = "a", Name = "A", ProviderName = TestProviderName };
        var stored = _dataProtectionProvider.CreateProtector(ProtectorName).Protect("stored");
        integration.Put(new TestSettings { Password = stored });

        await UpdateAsync(driver, integration, new TestViewModel { Host = "smtp.example.com", Password = new SecretInputViewModel() });

        Assert.Equal(stored, integration.GetOrCreate<TestSettings>().Password);
    }

    [Fact]
    public async Task Update_IntegrationOfAnotherProvider_IsIgnored()
    {
        var driver = CreateDriver();
        var integration = new Integration { Id = "a", Name = "A", ProviderName = "Other.Provider" };

        await UpdateAsync(driver, integration, new TestViewModel { Host = "smtp.example.com" });

        Assert.Null(driver.BoundPrefix);
        Assert.Equal(0, driver.EditCalls);
        Assert.Null(integration.Properties["TestSettings"]);
    }

    [Fact]
    public async Task Update_ReadOnlyIntegration_KeepsTheSettingsAndShowsTheEditor()
    {
        var driver = CreateDriver();
        var integration = new Integration { Id = "a", Name = "A", ProviderName = TestProviderName, IsReadOnly = true };
        integration.Put(new TestSettings { Host = "configured.example.com" });

        await UpdateAsync(driver, integration, new TestViewModel { Host = "smtp.example.com" });

        Assert.Null(driver.BoundPrefix);
        Assert.Equal(1, driver.EditCalls);
        Assert.Equal("configured.example.com", integration.GetOrCreate<TestSettings>().Host);
    }

    private TestDriver CreateDriver()
    {
        var services = new ServiceCollection()
            .AddSingleton<IDataProtectionProvider>(_dataProtectionProvider)
            .AddSingleton<IStringLocalizer<SecretInputViewModel>>(new PassThroughStringLocalizer<SecretInputViewModel>())
            .BuildServiceProvider();

        return new TestDriver(services);
    }

    private static async Task UpdateAsync(TestDriver driver, Integration integration, TestViewModel posted)
    {
        var updater = new Mock<IUpdateModel>();
        updater.SetupGet(u => u.ModelState).Returns(new ModelStateDictionary());
        updater.Setup(u => u.TryUpdateModelAsync(It.IsAny<TestViewModel>(), It.IsAny<string>()))
            .Callback<TestViewModel, string>((model, prefix) =>
            {
                model.Host = posted.Host;
                model.Password = posted.Password;
            })
            .ReturnsAsync(true);

        await ((IDisplayDriver<Integration>)driver).UpdateEditorAsync(integration, new UpdateEditorContext(new Shape(), string.Empty, false, string.Empty, null, null, updater.Object));
    }

    public sealed class TestSettings
    {
        public string Host { get; set; }

        public string Password { get; set; }

        public string PasswordSecretName { get; set; }
    }

    public sealed class TestViewModel
    {
        public string Host { get; set; }

        public SecretInputViewModel Password { get; set; }
    }

    private sealed class TestDriver : IntegrationProviderDisplayDriver<TestSettings>
    {
        public TestDriver(IServiceProvider serviceProvider)
            : base(TestProviderName, serviceProvider)
        {
        }

        public string BoundPrefix { get; private set; }

        public int EditCalls { get; private set; }

        protected override IDisplayResult EditSettings(Integration integration, TestSettings settings, BuildEditorContext context)
        {
            EditCalls++;

            return null;
        }

        protected override async Task UpdateSettingsAsync(Integration integration, TestSettings settings, UpdateEditorContext context)
        {
            var model = new TestViewModel();

            await context.Updater.TryUpdateModelAsync(model, Prefix);

            BoundPrefix = Prefix;
            settings.Host = model.Host;

            var password = await UpdateCredentialAsync(model.Password, context, nameof(model.Password), ProtectorName, settings.Password, settings.PasswordSecretName);

            if (password.Succeeded)
            {
                settings.Password = password.ProtectedValue;
                settings.PasswordSecretName = password.SecretName;
            }
        }
    }
}
