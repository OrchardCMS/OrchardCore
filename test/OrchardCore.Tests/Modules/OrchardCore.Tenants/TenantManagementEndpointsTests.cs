using System.Security.Claims;
using Fluid;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Abstractions.Setup;
using OrchardCore.Data;
using OrchardCore.Email;
using OrchardCore.Modules;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Models;
using OrchardCore.Environment.Shell.Removing;
using OrchardCore.Locking;
using OrchardCore.Locking.Distributed;
using OrchardCore.Recipes.Models;
using OrchardCore.RemoteManagement;
using OrchardCore.Security;
using OrchardCore.Setup.Services;
using OrchardCore.Tenants.Controllers;
using OrchardCore.Tenants.Endpoints.Management;
using OrchardCore.Tenants.Models;
using OrchardCore.Tenants.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Tenants;

public class TenantManagementEndpointsTests
{
    [Fact]
    public async Task TenantCapabilityProvider_AdvertisesTenantManagement()
    {
        var capabilities = await new TenantRemoteManagementCapabilityProvider().GetCapabilitiesAsync();
        var capability = Assert.Single(capabilities);

        Assert.Equal(TenantManagementApiEndpointConventions.CapabilityName, capability.Id);
        Assert.Equal("Tenants", capability.DisplayName);
        Assert.Equal(
            $"{RemoteManagementConstants.ProtocolMajorVersion}.{RemoteManagementConstants.ProtocolMinorVersion}",
            capability.Version);
    }

    [Fact]
    public void CreateTenantResponse_RedactsSecretsAndBuildsUrls()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("admin.example.com");
        httpContext.Features.Set(new ShellContextFeature
        {
            OriginalPathBase = "/root",
        });

        var shellSettings = new ShellSettings
        {
            Name = "TenantA",
            RequestUrlHost = "tenant-a.example.com,{host}",
            RequestUrlPrefix = "tenant-a",
            State = TenantState.Uninitialized,
        };

        shellSettings["Category"] = "Partners";
        shellSettings["Description"] = "Tenant description";
        shellSettings["DatabaseProvider"] = "SqlConnection";
        shellSettings["ConnectionString"] = "Server=db;User Id=orchard;Password=super-secret;";
        shellSettings["TablePrefix"] = "TenantA";
        shellSettings["Schema"] = "dbo";
        shellSettings["RecipeName"] = "Blog";
        shellSettings["FeatureProfile"] = "ProfileA, ProfileB";
        shellSettings["Secret"] = "tenant-secret";

        var clock = new Mock<IClock>();
        clock.SetupGet(c => c.UtcNow).Returns(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var response = TenantManagementEndpoints.CreateTenantResponse(
            httpContext,
            shellSettings,
            new EphemeralDataProtectionProvider(),
            clock.Object);

        Assert.Equal("TenantA", response.Name);
        Assert.Equal(["ProfileA", "ProfileB"], response.FeatureProfiles);
        Assert.Equal(["https://tenant-a.example.com/root/tenant-a"], response.Urls);
        Assert.Equal("https://tenant-a.example.com/root/tenant-a", response.PrimaryUrl);
        Assert.StartsWith("https://tenant-a.example.com/root/tenant-a?token=", response.SetupUrl, StringComparison.Ordinal);
        Assert.DoesNotContain("super-secret", response.ConnectionString, StringComparison.Ordinal);
        Assert.True(response.CanDelete);
        Assert.False(response.CanStart);
        Assert.False(response.CanStop);
    }

    [Fact]
    public void CreateTenantResponse_McpToolCall_OmitsTheSetupUrl()
    {
        var httpContext = CreateHttpContext();
        httpContext.MarkAsMcpToolCall();
        var shellSettings = new ShellSettings { Name = "TenantA", RequestUrlPrefix = "tenant-a", State = TenantState.Uninitialized };

        var response = TenantManagementEndpoints.CreateTenantResponse(httpContext, shellSettings, new EphemeralDataProtectionProvider(), Mock.Of<IClock>());

        Assert.Null(response.SetupUrl);
        Assert.NotNull(response.PrimaryUrl);
    }

    [Theory]
    [InlineData("Server=other", StatusCodes.Status400BadRequest)]
    [InlineData("Server=current", StatusCodes.Status200OK)]
    public async Task UpdateAsync_McpToolCallWithAConnectionString_OnlyAcceptsTheCurrentOne(string connectionString, int expected)
    {
        var tenantSettings = new ShellSettings { Name = "TenantA", State = TenantState.Uninitialized };
        tenantSettings["ConnectionString"] = "Server=current";
        var httpContext = CreateHttpContext();
        httpContext.MarkAsMcpToolCall();

        var result = await UpdateAsync(httpContext, tenantSettings, new TenantManagementEndpoints.TenantUpdateRequest { ConnectionString = connectionString });

        Assert.Equal(expected, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Equal("Server=current", tenantSettings["ConnectionString"]);
    }

    [Fact]
    public async Task CreateAsync_McpToolCallWithAConnectionString_ReturnsBadRequest()
    {
        var httpContext = CreateHttpContext();
        httpContext.MarkAsMcpToolCall();
        var distributedLock = new Mock<IDistributedLock>();
        distributedLock.Setup(value => value.TryAcquireLockAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<TimeSpan?>()))
            .ReturnsAsync((Mock.Of<ILocker>(), true));

        var result = await TenantManagementEndpoints.CreateAsync(
            httpContext,
            new TenantManagementEndpoints.TenantCreateRequest { Name = "TenantA", ConnectionString = "Server=db;Password=secret" },
            Mock.Of<IShellHost>(),
            new ShellSettings { Name = ShellSettings.DefaultShellName },
            Mock.Of<IShellSettingsManager>(),
            CreateAuthorizationService(),
            Mock.Of<IDataProtectionProvider>(),
            Mock.Of<IClock>(),
            [],
            Mock.Of<ITenantValidator>(),
            null,
            CreateLocalizer(),
            Mock.Of<ILogger<TenantApiController>>(),
            distributedLock.Object);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_MissingTenant_ReturnsNotFound()
    {
        var authorization = new Mock<IAuthorizationService>();
        authorization.Setup(service => service.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());
        var shellHost = new Mock<IShellHost>();
        ShellSettings missing = null;
        shellHost.Setup(host => host.TryGetSettings("Missing", out missing)).Returns(false);
        var localizer = new Mock<IStringLocalizer<TenantApiController>>();
        localizer.Setup(value => value[It.IsAny<string>()]).Returns((string name) => new LocalizedString(name, name));

        using var services = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();
        var result = await TenantManagementEndpoints.DeleteAsync(
            new DefaultHttpContext { RequestServices = services },
            "Missing",
            shellHost.Object,
            new ShellSettings { Name = ShellSettings.DefaultShellName },
            Mock.Of<IShellRemovalManager>(),
            authorization.Object,
            Options.Create(new global::OrchardCore.Tenants.TenantsOptions { TenantRemovalAllowed = true }),
            localizer.Object,
            Mock.Of<ILogger<TenantApiController>>());

        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    [Fact]
    public void MatchesCreateRequest_IdenticalSettings_ReturnsTrue()
    {
        var settings = new ShellSettings
        {
            Name = "TenantA",
            RequestUrlPrefix = "tenant-a",
        };
        settings["DatabaseProvider"] = "Sqlite";
        settings["TablePrefix"] = "TenantA";
        settings["RecipeName"] = "SaaS";
        var model = new TenantApiModel
        {
            Name = "TenantA",
            RequestUrlPrefix = "tenant-a",
            DatabaseProvider = "Sqlite",
            TablePrefix = "TenantA",
            RecipeName = "SaaS",
        };

        Assert.True(TenantManagementEndpoints.MatchesCreateRequest(settings, model));

        model.Description = "Different";
        Assert.False(TenantManagementEndpoints.MatchesCreateRequest(settings, model));
    }

    [Fact]
    public async Task StopAsync_DefaultTenant_IsRejected()
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };
        var shellHost = new Mock<IShellHost>();
        shellHost.Setup(host => host.TryGetSettings(ShellSettings.DefaultShellName, out defaultSettings)).Returns(true);

        var result = await TenantManagementEndpoints.StopAsync(
            CreateHttpContext(),
            ShellSettings.DefaultShellName,
            shellHost.Object,
            defaultSettings,
            CreateAuthorizationService(),
            Mock.Of<IDataProtectionProvider>(),
            Mock.Of<IClock>(),
            CreateLocalizer());

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Equal(TenantState.Running, defaultSettings.State);
        shellHost.Verify(host => host.UpdateShellSettingsAsync(It.IsAny<ShellSettings>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EnableRemoteManagementAsync_WithoutConfigurationPermission_IsForbidden(bool provisionClient)
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync((ClaimsPrincipal _, object _, IEnumerable<IAuthorizationRequirement> requirements) =>
                requirements.OfType<PermissionRequirement>().Any(requirement => requirement.Permission.Name == RemoteManagementPermissions.ManageRemoteManagementConfiguration.Name)
                    ? AuthorizationResult.Failed()
                    : AuthorizationResult.Success());
        var shellHost = new Mock<IShellHost>(MockBehavior.Strict);

        var result = await TenantManagementEndpoints.EnableRemoteManagementAsync(
            CreateHttpContext(),
            "TenantA",
            shellHost.Object,
            defaultSettings,
            authorizationService.Object,
            CreateLocalizer(),
            Mock.Of<ILogger<TenantApiController>>(),
            provisionClient);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        shellHost.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DisableRemoteManagementAsync_WithoutConfigurationPermission_IsForbidden()
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync((ClaimsPrincipal _, object _, IEnumerable<IAuthorizationRequirement> requirements) =>
                requirements.OfType<PermissionRequirement>().Any(requirement => requirement.Permission.Name == RemoteManagementPermissions.ManageRemoteManagementConfiguration.Name)
                    ? AuthorizationResult.Failed()
                    : AuthorizationResult.Success());
        var shellHost = new Mock<IShellHost>(MockBehavior.Strict);

        var result = await TenantManagementEndpoints.DisableRemoteManagementAsync(
            CreateHttpContext(), "TenantA", shellHost.Object, defaultSettings, authorizationService.Object,
            CreateLocalizer(), Mock.Of<ILogger<TenantApiController>>());

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        shellHost.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DisableRemoteManagementAsync_DefaultTenant_IsRejected()
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };
        var shellHost = new Mock<IShellHost>();
        shellHost.Setup(host => host.TryGetSettings(ShellSettings.DefaultShellName, out defaultSettings)).Returns(true);

        var result = await TenantManagementEndpoints.DisableRemoteManagementAsync(
            CreateHttpContext(), ShellSettings.DefaultShellName, shellHost.Object, defaultSettings, CreateAuthorizationService(),
            CreateLocalizer(), Mock.Of<ILogger<TenantApiController>>());

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        shellHost.Verify(host => host.GetScopeAsync(It.IsAny<ShellSettings>()), Times.Never);
    }

    [Theory]
    [InlineData(TenantState.Disabled)]
    [InlineData(TenantState.Uninitialized)]
    public async Task DisableRemoteManagementAsync_TenantNotRunning_ReturnsConflict(TenantState state)
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };
        var tenant = new ShellSettings { Name = "TenantA", State = state };
        var shellHost = new Mock<IShellHost>();
        shellHost.Setup(host => host.TryGetSettings("TenantA", out tenant)).Returns(true);

        var result = await TenantManagementEndpoints.DisableRemoteManagementAsync(
            CreateHttpContext(), "TenantA", shellHost.Object, defaultSettings, CreateAuthorizationService(),
            CreateLocalizer(), Mock.Of<ILogger<TenantApiController>>());

        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    [Fact]
    public async Task ReloadAsync_RunningTenant_ReloadsItsShell()
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };
        var tenant = new ShellSettings { Name = "TenantA", State = TenantState.Running };
        var shellHost = new Mock<IShellHost>();
        shellHost.Setup(host => host.TryGetSettings("TenantA", out tenant)).Returns(true);

        var result = await TenantManagementEndpoints.ReloadAsync(
            CreateHttpContext(), "TenantA", shellHost.Object, defaultSettings, CreateAuthorizationService(), CreateLocalizer());

        var response = Assert.IsType<Ok<TenantManagementEndpoints.TenantOperationResponse>>(result).Value;
        Assert.Equal("reload", response.Action);
        Assert.Equal("TenantA", response.Name);
        shellHost.Verify(host => host.ReloadShellContextAsync(tenant, true), Times.Once);
    }

    [Theory]
    [InlineData(TenantState.Disabled, StatusCodes.Status409Conflict)]
    [InlineData(TenantState.Uninitialized, StatusCodes.Status409Conflict)]
    public async Task ReloadAsync_TenantNotRunning_ReturnsConflict(TenantState state, int expected)
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };
        var tenant = new ShellSettings { Name = "TenantA", State = state };
        var shellHost = new Mock<IShellHost>();
        shellHost.Setup(host => host.TryGetSettings("TenantA", out tenant)).Returns(true);

        var result = await TenantManagementEndpoints.ReloadAsync(
            CreateHttpContext(), "TenantA", shellHost.Object, defaultSettings, CreateAuthorizationService(), CreateLocalizer());

        Assert.Equal(expected, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        shellHost.Verify(host => host.ReloadShellContextAsync(It.IsAny<ShellSettings>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task ReloadAsync_UnknownTenant_ReturnsNotFound()
    {
        var defaultSettings = new ShellSettings { Name = ShellSettings.DefaultShellName, State = TenantState.Running };

        var result = await TenantManagementEndpoints.ReloadAsync(
            CreateHttpContext(), "Missing", Mock.Of<IShellHost>(), defaultSettings, CreateAuthorizationService(), CreateLocalizer());

        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    [Theory]
    [InlineData(null, "ProfileA,ProfileB")]
    [InlineData(new string[0], "")]
    [InlineData(new[] { "ProfileC" }, "ProfileC")]
    public async Task UpdateAsync_FeatureProfiles_AreOnlyChangedWhenSupplied(string[] requested, string expected)
    {
        var tenantSettings = new ShellSettings { Name = "TenantA", State = TenantState.Running };
        tenantSettings["FeatureProfile"] = "ProfileA,ProfileB";

        var result = await UpdateAsync(CreateHttpContext(), tenantSettings, new TenantManagementEndpoints.TenantUpdateRequest { FeatureProfiles = requested });

        Assert.Equal(StatusCodes.Status200OK, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.Equal(expected, tenantSettings["FeatureProfile"]);
    }

    private static Task<IResult> UpdateAsync(HttpContext httpContext, ShellSettings tenantSettings, TenantManagementEndpoints.TenantUpdateRequest request)
    {
        var shellHost = new Mock<IShellHost>();
        shellHost.Setup(host => host.TryGetSettings("TenantA", out tenantSettings)).Returns(true);
        var shellSettingsManager = new Mock<IShellSettingsManager>();
        shellSettingsManager.Setup(manager => manager.CreateDefaultSettings()).Returns(new ShellSettings());
        var tenantValidator = new Mock<ITenantValidator>();
        tenantValidator.Setup(validator => validator.ValidateAsync(It.IsAny<TenantModelBase>())).ReturnsAsync([]);

        return TenantManagementEndpoints.UpdateAsync(
            httpContext,
            "TenantA",
            request,
            shellHost.Object,
            new ShellSettings { Name = ShellSettings.DefaultShellName },
            shellSettingsManager.Object,
            CreateAuthorizationService(),
            Mock.Of<IDataProtectionProvider>(),
            Mock.Of<IClock>(),
            [],
            tenantValidator.Object,
            new TenantDatabasePatternResolver(
                new FluidParser(),
                Options.Create(new global::OrchardCore.Tenants.TenantsOptions()),
                Mock.Of<IStringLocalizer<TenantDatabasePatternResolver>>()),
            CreateLocalizer(),
            Mock.Of<ILogger<TenantApiController>>());
    }

    [Fact]
    public async Task CreateAsync_MissingBody_ReturnsBadRequest()
    {
        var result = await TenantManagementEndpoints.CreateAsync(
            CreateHttpContext(),
            null,
            Mock.Of<IShellHost>(),
            new ShellSettings { Name = ShellSettings.DefaultShellName },
            Mock.Of<IShellSettingsManager>(),
            CreateAuthorizationService(),
            Mock.Of<IDataProtectionProvider>(),
            Mock.Of<IClock>(),
            [],
            Mock.Of<ITenantValidator>(),
            null,
            CreateLocalizer(),
            Mock.Of<ILogger<TenantApiController>>(),
            Mock.Of<IDistributedLock>());

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("example.test");
        return httpContext;
    }

    private static IAuthorizationService CreateAuthorizationService()
    {
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        return authorizationService.Object;
    }

    private static IStringLocalizer<TenantApiController> CreateLocalizer()
    {
        var localizer = new Mock<IStringLocalizer<TenantApiController>>();
        localizer
            .Setup(value => value[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns<string, object[]>((name, _) => new LocalizedString(name, name));
        localizer
            .Setup(value => value[It.IsAny<string>()])
            .Returns<string>(name => new LocalizedString(name, name));

        return localizer.Object;
    }

    [Fact]
    public async Task SetupAsync_UninitializedTenant_ExecutesSetupWithoutReturningPassword()
    {
        var tenantSettings = new ShellSettings
        {
            Name = "TenantA",
            State = TenantState.Uninitialized,
        };
        tenantSettings["RecipeName"] = "SaaS";

        var shellHost = new Mock<IShellHost>();
        shellHost
            .Setup(host => host.TryGetSettings("TenantA", out tenantSettings))
            .Returns(true);

        var shellSettingsManager = new Mock<IShellSettingsManager>();
        shellSettingsManager
            .Setup(manager => manager.CreateDefaultSettings())
            .Returns(new ShellSettings());

        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        SetupContext capturedContext = null;
        var setupService = new Mock<ISetupService>();
        setupService
            .Setup(service => service.GetSetupRecipesAsync())
            .ReturnsAsync([new RecipeDescriptor { Name = "SaaS" }]);
        setupService
            .Setup(service => service.SetupAsync(It.IsAny<SetupContext>()))
            .Callback<SetupContext>(context =>
            {
                capturedContext = context;
                tenantSettings.State = TenantState.Running;
            })
            .ReturnsAsync("execution-id");

        var emailValidator = new Mock<IEmailAddressValidator>();
        emailValidator.Setup(validator => validator.Validate("admin@example.com")).Returns(true);
        var localizer = Mock.Of<IStringLocalizer<TenantApiController>>();
        var patternResolver = new TenantDatabasePatternResolver(
            new FluidParser(),
            Options.Create(new global::OrchardCore.Tenants.TenantsOptions()),
            Mock.Of<IStringLocalizer<TenantDatabasePatternResolver>>());
        var distributedLock = new Mock<IDistributedLock>();
        distributedLock
            .Setup(@lock => @lock.TryAcquireLockAsync(
                "TENANT_SETUP_TENANTA",
                TimeSpan.FromSeconds(3),
                TimeSpan.FromHours(1)))
            .ReturnsAsync((Mock.Of<ILocker>(), true));
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("cms.example.com");

        var result = await TenantManagementEndpoints.SetupAsync(
            httpContext,
            "TenantA",
            new TenantManagementEndpoints.TenantSetupRequest
            {
                SiteName = "Tenant A",
                UserName = "admin",
                Email = "admin@example.com",
                Password = "Secret1!",
                SiteTimeZone = "Etc/UTC",
                DatabaseProvider = "sqlite",
            },
            shellHost.Object,
            new ShellSettings { Name = ShellSettings.DefaultShellName },
            shellSettingsManager.Object,
            authorizationService.Object,
            new EphemeralDataProtectionProvider(),
            Mock.Of<IClock>(),
            setupService.Object,
            emailValidator.Object,
            Options.Create(new IdentityOptions()),
            [new DatabaseProvider { Name = "Sqlite", Value = "Sqlite" }],
            patternResolver,
            distributedLock.Object,
            localizer,
            Mock.Of<ILogger<TenantApiController>>());

        Assert.Equal(StatusCodes.Status200OK, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        Assert.NotNull(capturedContext);
        Assert.Equal("Secret1!", capturedContext.Properties[SetupConstants.AdminPassword]);
        Assert.Equal("Sqlite", capturedContext.Properties[SetupConstants.DatabaseProvider]);
        Assert.DoesNotContain("Secret1!", result.ToString(), StringComparison.Ordinal);
        distributedLock.Verify(@lock => @lock.TryAcquireLockAsync(
            "TENANT_SETUP_TENANTA",
            TimeSpan.FromSeconds(3),
            TimeSpan.FromHours(1)), Times.Once);
    }
}
