using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using OrchardCore.Admin;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Localization;
using LocalizationStartup = OrchardCore.Localization.Startup;

namespace OrchardCore.Tests.Modules.OrchardCore.Localization;

public class RequestLocalizationCookieNamesTests
{
    [Fact]
    public void AdminCulturePicker_NoConfiguration_EachProviderReadsItsOwnCookie()
    {
        var options = CreateOptions([]);

        Assert.Equal("admin_culture_v1", GetAdminProvider(options).CookieName);
        Assert.Equal(".AspNetCore.Culture", GetVisitorProvider(options).CookieName);
    }

    [Fact]
    public void AdminCulturePicker_ConfiguredNames_EachProviderReadsItsConfiguredCookie()
    {
        var options = CreateOptions(new Dictionary<string, string>
        {
            ["Cookies:Localization:Culture"] = "custom_culture",
            ["Cookies:Localization:AdminCulture"] = "custom_admin_culture",
        });

        Assert.Equal("custom_admin_culture", GetAdminProvider(options).CookieName);
        Assert.Equal("custom_culture", GetVisitorProvider(options).CookieName);
    }

    [Fact]
    public void AdminCulturePicker_AdminProviderStaysFirst()
    {
        var options = CreateOptions([]);

        Assert.IsType<AdminCookieCultureProvider>(options.RequestCultureProviders[0]);
    }

    private static RequestLocalizationOptions CreateOptions(Dictionary<string, string> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        var services = new ServiceCollection()
            .AddSingleton<IShellConfiguration>(new ShellConfiguration(configuration))
            .AddSingleton(new ShellSettings { Name = "My Tenant", VersionId = "v1" });

        services.AddOptions<AdminOptions>();

        // The order a shell configures them in: the 'OrchardCore.Localization' startup first (-100), then the admin culture picker.
        new LocalizationStartup().ConfigureServices(services);
        new CulturePickerStartup().ConfigureServices(services);

        return services.BuildServiceProvider().GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;
    }

    private static AdminCookieCultureProvider GetAdminProvider(RequestLocalizationOptions options)
        => Assert.Single(options.RequestCultureProviders.OfType<AdminCookieCultureProvider>());

    private static CookieRequestCultureProvider GetVisitorProvider(RequestLocalizationOptions options)
        => (CookieRequestCultureProvider)Assert.Single(
            options.RequestCultureProviders,
            provider => provider.GetType() == typeof(CookieRequestCultureProvider));
}
