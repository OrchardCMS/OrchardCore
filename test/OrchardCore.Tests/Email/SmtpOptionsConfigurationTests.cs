using Fluid;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrchardCore.Email;
using OrchardCore.Email.Smtp.Services;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Configuration;

namespace OrchardCore.Tests.Email;

public class SmtpOptionsConfigurationTests
{
    [Theory]
    [InlineData("/", null)]
    [InlineData("/Outbound", "Outbound")]
    [InlineData("Outbound", "Outbound")]
    [InlineData("Email/Outbound", "Email\\Outbound")]
    public async Task Configure_Default_ResolvesPickupDirectoryLocationUnderDefaultTenantBase(string pickupDirectoryLocation, string expectedRelativePath)
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "Default",
        };
        var sut = CreateSut(
            appDataPath,
            shellSettings,
            pickupDirectoryLocation: pickupDirectoryLocation);

        var options = await sut.CreateAsync();

        var expectedBasePath = Path.GetFullPath(Path.Combine(appDataPath, "Sites", shellSettings.Name, "Emails"));
        var expectedPath = string.IsNullOrEmpty(expectedRelativePath)
            ? expectedBasePath
            : Path.Combine(expectedBasePath, expectedRelativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar));

        Assert.Equal(expectedBasePath, options.PickupDirectoryLocationBase);
        Assert.Equal(expectedPath, options.PickupDirectoryLocation);
    }

    [Fact]
    public async Task Configure_Default_UsesConfiguredPickupDirectoryLocationBaseWithFluidTokens()
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "TenantA",
        };
        var sut = CreateSut(
            appDataPath,
            shellSettings,
            pickupDirectoryLocation: "/Outbound",
            shellConfigurationValues: new Dictionary<string, string>
            {
                ["Email:Smtp:PickupDirectoryLocationBase"] = @"{{ AppData }}\Drops\{{ ShellSettings.Name }}",
            });

        var options = await sut.CreateAsync();

        var expectedBasePath = Path.GetFullPath(Path.Combine(appDataPath, "Drops", shellSettings.Name));
        Assert.Equal(expectedBasePath, options.PickupDirectoryLocationBase);
        Assert.Equal(Path.Combine(expectedBasePath, "Outbound"), options.PickupDirectoryLocation);
    }

    [Theory]
    [InlineData("OrchardCore_Email_Smtp:PickupDirectoryLocationBase")]
    [InlineData("OrchardCore_Email:PickupDirectoryLocationBase")]
    public async Task Configure_LegacySection_UsesConfiguredPickupDirectoryLocationBase(string key)
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "TenantA",
        };
        var sut = CreateSut(
            appDataPath,
            shellSettings,
            pickupDirectoryLocation: "/",
            shellConfigurationValues: new Dictionary<string, string>
            {
                [key] = @"{{ AppData }}\Legacy",
            });

        var options = await sut.CreateAsync();

        Assert.Equal(Path.GetFullPath(Path.Combine(appDataPath, "Legacy")), options.PickupDirectoryLocationBase);
    }

    [Fact]
    public async Task Configure_BothSections_SectionPickupDirectoryLocationBaseWins()
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "TenantA",
        };
        var sut = CreateSut(
            appDataPath,
            shellSettings,
            pickupDirectoryLocation: "/",
            shellConfigurationValues: new Dictionary<string, string>
            {
                ["OrchardCore_Email_Smtp:PickupDirectoryLocationBase"] = @"{{ AppData }}\Legacy",
                ["Email:Smtp:PickupDirectoryLocationBase"] = @"{{ AppData }}\Current",
            });

        var options = await sut.CreateAsync();

        Assert.Equal(Path.GetFullPath(Path.Combine(appDataPath, "Current")), options.PickupDirectoryLocationBase);
    }

    [Theory]
    [InlineData("..\\..\\Shared")]
    [InlineData("~/Emails")]
    [InlineData(".\\Drafts")]
    [InlineData("Email\\..\\Shared")]
    [InlineData("C:\\Emails")]
    [InlineData("\\\\server\\share\\Emails")]
    public async Task Configure_DisablesPickupDirectoryOutsideConfiguredBase_Succeeds(string pickupDirectoryLocation)
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "Default",
        };
        var sut = CreateSut(
            appDataPath,
            shellSettings,
            pickupDirectoryLocation: pickupDirectoryLocation);

        var options = await sut.CreateAsync();

        Assert.Null(options.PickupDirectoryLocationBase);
        Assert.Null(options.PickupDirectoryLocation);
        Assert.False(options.IsEnabled);
    }

    [Fact]
    public void PostConfigure_Default_ResolvesDefaultPickupDirectoryLocationBase()
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "Default",
        };
        var sut = new DefaultSmtpOptionsConfiguration(
            new FluidParser(),
            Options.Create(new ShellOptions
            {
                ShellsApplicationDataPath = appDataPath,
            }),
            shellSettings,
            NullLogger<DefaultSmtpOptionsConfiguration>.Instance);
        var options = new DefaultSmtpOptions
        {
            DefaultSender = "admin@example.com",
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
        };

        sut.PostConfigure(Options.DefaultName, options);

        var expectedBasePath = Path.GetFullPath(Path.Combine(appDataPath, "Sites", shellSettings.Name, "Emails"));
        Assert.Equal(expectedBasePath, options.PickupDirectoryLocationBase);
        Assert.Equal(expectedBasePath, options.PickupDirectoryLocation);
        Assert.True(options.IsEnabled);
    }

    [Fact]
    public void PostConfigure_DisablesDefaultPickupDirectoryLocationOutsideConfiguredBase_Succeeds()
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "Default",
        };
        var sut = new DefaultSmtpOptionsConfiguration(
            new FluidParser(),
            Options.Create(new ShellOptions
            {
                ShellsApplicationDataPath = appDataPath,
            }),
            shellSettings,
            NullLogger<DefaultSmtpOptionsConfiguration>.Instance);
        var options = new DefaultSmtpOptions
        {
            DefaultSender = "admin@example.com",
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
            PickupDirectoryLocation = "..\\..\\Shared",
        };

        sut.PostConfigure(Options.DefaultName, options);

        Assert.Null(options.PickupDirectoryLocationBase);
        Assert.Null(options.PickupDirectoryLocation);
        Assert.False(options.IsEnabled);
    }

    [Fact]
    public void PostConfigure_Default_UsesSlashRootForConfiguredPickupDirectoryLocation()
    {
        var appDataPath = GetRootedPath("App", "App_Data");
        var shellSettings = new ShellSettings
        {
            Name = "Default",
        };
        var sut = new DefaultSmtpOptionsConfiguration(
            new FluidParser(),
            Options.Create(new ShellOptions
            {
                ShellsApplicationDataPath = appDataPath,
            }),
            shellSettings,
            NullLogger<DefaultSmtpOptionsConfiguration>.Instance);
        var options = new DefaultSmtpOptions
        {
            DefaultSender = "admin@example.com",
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
            PickupDirectoryLocationBase = @"{{ AppData }}\Drops\{{ ShellSettings.Name }}",
            PickupDirectoryLocation = "/",
        };

        sut.PostConfigure(Options.DefaultName, options);

        var expectedBasePath = Path.GetFullPath(Path.Combine(appDataPath, "Drops", shellSettings.Name));
        Assert.Equal(expectedBasePath, options.PickupDirectoryLocationBase);
        Assert.Equal(expectedBasePath, options.PickupDirectoryLocation);
        Assert.True(options.IsEnabled);
    }

    private static Sut CreateSut(
        string appDataPath,
        ShellSettings shellSettings,
        string pickupDirectoryLocation,
        IDictionary<string, string> shellConfigurationValues = null)
    {
        var settings = new SmtpSettings
        {
            DefaultSender = "admin@example.com",
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
            PickupDirectoryLocation = pickupDirectoryLocation,
        };

        var shellConfiguration = new ShellConfiguration(new ConfigurationBuilder()
            .AddInMemoryCollection(shellConfigurationValues ?? new Dictionary<string, string>())
            .Build());

        var factory = new SmtpIntegrationOptionsFactory(
            new FluidParser(),
            shellConfiguration,
            Options.Create(new ShellOptions
            {
                ShellsApplicationDataPath = appDataPath,
            }),
            shellSettings,
            new EphemeralDataProtectionProvider(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<SmtpIntegrationOptionsFactory>.Instance);

        return new Sut(factory, settings);
    }

    private sealed record Sut(SmtpIntegrationOptionsFactory Factory, SmtpSettings Settings)
    {
        public Task<SmtpOptions> CreateAsync()
            => Factory.CreateAsync(Settings, isEnabled: true);
    }

    private static string GetRootedPath(params string[] segments)
        => Path.GetFullPath(Path.Combine([Path.DirectorySeparatorChar.ToString(), .. segments]));
}
