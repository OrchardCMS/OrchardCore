using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using OpenIddict.Validation;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell;
using OrchardCore.OpenId.Secrets;
using OrchardCore.OpenId.Settings;
using OrchardCore.Secrets;
using OrchardCore.Settings;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Users;
using Secret = OrchardCore.Secrets.Secret;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public class OpenIdSecretsTokenValidationTests
{
    private const string ClientId = "secrets-client";
    private const string ClientSecret = "ClientSecret01_";
    private const string ScopeName = "tenant-api";
    private const string SigningSecretName = "SigningKey";
    private const string EncryptionSecretName = "EncryptionKey";
    private const string RemoteAuthority = "https://idp.example.com/";

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public async Task ValidateToken_JwtIssuedBySameTenant_IsAccepted(bool useSigningSecret, bool useEncryptionSecret, bool useRsaKeys)
    {
        // Arrange
        using var context = CreateContextWithoutPermissions();
        await context.InitializeAsync();
        await SetupServerAsync(context, audienceTenantName: context.TenantName, disableAccessTokenEncryption: !useEncryptionSecret);
        await SetupValidationAsync(context, serverTenantName: context.TenantName);
        await SelectSecretsAsync(context, useSigningSecret, useEncryptionSecret, useRsaKeys);

        // Act
        var statusCode = await CallApiWithoutPermissionsAsync(context, await RequestAccessTokenAsync(context));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, statusCode);
    }

    [Fact]
    public async Task ValidateToken_JwtIssuedByAnotherTenantWithSecretKeys_IsAccepted()
    {
        // Arrange
        using var serverContext = new SiteContext();
        await serverContext.InitializeAsync();
        using var apiContext = CreateContextWithoutPermissions();
        await apiContext.InitializeAsync();
        await SetupServerAsync(serverContext, audienceTenantName: apiContext.TenantName, disableAccessTokenEncryption: false);
        await SelectSecretsAsync(serverContext, useSigningSecret: true, useEncryptionSecret: true, useRsaKeys: false);
        await SetupValidationAsync(apiContext, serverTenantName: serverContext.TenantName);

        // Act
        var statusCode = await CallApiWithoutPermissionsAsync(apiContext, await RequestAccessTokenAsync(serverContext));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, statusCode);
    }

    [Fact]
    public async Task ValidateToken_JwtAfterKeysOfAnotherTenantAreReplaced_UsesTheNewKeys()
    {
        // Arrange
        using var serverContext = new SiteContext();
        await serverContext.InitializeAsync();
        using var apiContext = CreateContextWithoutPermissions();
        await apiContext.InitializeAsync();
        await SetupServerAsync(serverContext, audienceTenantName: apiContext.TenantName, disableAccessTokenEncryption: false);
        await SetupValidationAsync(apiContext, serverTenantName: serverContext.TenantName);

        // Build the validation options before the keys change.
        await CallApiWithoutPermissionsAsync(apiContext, await RequestAccessTokenAsync(serverContext));
        await SelectSecretsAsync(serverContext, useSigningSecret: true, useEncryptionSecret: true, useRsaKeys: false);
        var replacedKeyToken = await RequestAccessTokenAsync(serverContext);
        Assert.Equal(HttpStatusCode.Forbidden, await CallApiWithoutPermissionsAsync(apiContext, replacedKeyToken));

        // Act, this creates new keys under the same secret names.
        await SelectSecretsAsync(serverContext, useSigningSecret: true, useEncryptionSecret: true, useRsaKeys: false);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, await CallApiWithoutPermissionsAsync(apiContext, replacedKeyToken));
        Assert.Equal(HttpStatusCode.Forbidden, await CallApiWithoutPermissionsAsync(apiContext, await RequestAccessTokenAsync(serverContext)));
    }

    [Fact]
    public async Task ValidateToken_JwtAfterServerFeatureOfAnotherTenantIsEnabledAgain_IsAccepted()
    {
        // Arrange
        using var serverContext = new SiteContext();
        await serverContext.InitializeAsync();
        using var apiContext = CreateContextWithoutPermissions();
        await apiContext.InitializeAsync();
        await SetupServerAsync(serverContext, audienceTenantName: apiContext.TenantName, disableAccessTokenEncryption: false);
        await SetupValidationAsync(apiContext, serverTenantName: serverContext.TenantName);
        await CallApiWithoutPermissionsAsync(apiContext, await RequestAccessTokenAsync(serverContext));

        // Act, the validating tenant is used while the server is unavailable.
        await SetServerFeatureAsync(serverContext, enable: false);
        await CallApiWithoutPermissionsAsync(apiContext, "token");
        await SetServerFeatureAsync(serverContext, enable: true);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, await CallApiWithoutPermissionsAsync(apiContext, await RequestAccessTokenAsync(serverContext)));
    }

    [Fact]
    public async Task ValidationOptions_RemoteAuthorityInTenantWithServer_KeepTheRemoteAuthority()
    {
        // Arrange
        using var context = new SiteContext();
        await context.InitializeAsync();
        await SetupServerAsync(context, audienceTenantName: context.TenantName, disableAccessTokenEncryption: false);
        await SetupValidationAsync(context, new JsonObject { ["Authority"] = RemoteAuthority, ["Audience"] = ScopeName });

        await context.UsingTenantScopeAsync(scope =>
        {
            // Act
            var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<OpenIddictValidationOptions>>().CurrentValue;

            // Assert
            Assert.Equal(new Uri(RemoteAuthority), options.Issuer);
            Assert.Null(options.Configuration);

            return Task.CompletedTask;
        });
    }

    private static Task SetServerFeatureAsync(SiteContext context, bool enable)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync()).Where(feature => feature.Id == "OrchardCore.OpenId.Server");

            if (enable)
            {
                await featuresManager.EnableFeaturesAsync(features, force: true);
            }
            else
            {
                await featuresManager.DisableFeaturesAsync(features, force: true);
            }
        });

    // The API answers 403 to an accepted token without permissions and 401 to a rejected token.
    private static SiteContext CreateContextWithoutPermissions()
        => new SiteContext().WithPermissionsContext(new PermissionsContext { UsePermissionsContext = true });

    private static Task SetupServerAsync(SiteContext context, string audienceTenantName, bool disableAccessTokenEncryption)
        => RecipeHelpers.RunRecipeAsync(context, new JsonObject
        {
            ["steps"] = new JsonArray
            {
                new JsonObject
                {
                    ["name"] = "Feature",
                    ["enable"] = new JsonArray(
                        "OrchardCore.OpenId",
                        "OrchardCore.OpenId.Management",
                        "OrchardCore.OpenId.Server",
                        "OrchardCore.Secrets",
                        "OrchardCore.OpenId.Secrets"),
                },
                new JsonObject
                {
                    ["name"] = nameof(OpenIdServerSettings),
                    ["AccessTokenFormat"] = nameof(OpenIdServerSettings.TokenFormat.JsonWebToken),
                    ["AllowClientCredentialsFlow"] = true,
                    ["DisableAccessTokenEncryption"] = disableAccessTokenEncryption,
                    ["EnableTokenEndpoint"] = true,
                },
                new JsonObject
                {
                    ["name"] = "OpenIdScope",
                    ["ScopeName"] = ScopeName,
                    ["DisplayName"] = "Tenant API",
                    ["Resources"] = "oct:" + audienceTenantName,
                },
                new JsonObject
                {
                    ["name"] = "OpenIdApplication",
                    ["ClientId"] = ClientId,
                    ["ClientSecret"] = ClientSecret,
                    ["DisplayName"] = "Secrets Test Application",
                    ["Type"] = "confidential",
                    ["AllowClientCredentialsFlow"] = true,
                    ["RoleEntries"] = new JsonArray(new JsonObject { ["Name"] = "Administrator" }),
                    ["ScopeEntries"] = new JsonArray(new JsonObject { ["Name"] = ScopeName }),
                },
            },
        });

    private static Task SetupValidationAsync(SiteContext context, string serverTenantName)
        => SetupValidationAsync(context, new JsonObject { ["Tenant"] = serverTenantName });

    private static Task SetupValidationAsync(SiteContext context, JsonObject settings)
    {
        settings["name"] = nameof(OpenIdValidationSettings);

        return RecipeHelpers.RunRecipeAsync(context, new JsonObject
        {
            ["steps"] = new JsonArray
            {
                new JsonObject
                {
                    ["name"] = "Feature",
                    ["enable"] = new JsonArray("OrchardCore.OpenId", "OrchardCore.OpenId.Validation"),
                },
                settings,
            },
        });
    }

    private static Task SelectSecretsAsync(SiteContext context, bool useSigningSecret, bool useEncryptionSecret, bool useRsaKeys)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var secretManager = scope.ServiceProvider.GetRequiredService<ISecretManager>();
            await secretManager.SaveSecretAsync(SigningSecretName, CreateKeySecret(useRsaKeys));
            await secretManager.SaveSecretAsync(EncryptionSecretName, CreateKeySecret(useRsaKeys));

            var siteService = scope.ServiceProvider.GetRequiredService<ISiteService>();
            var site = await siteService.LoadSiteSettingsAsync();
            site.Put(new OpenIdSecretSettings
            {
                SigningKeySecretName = useSigningSecret ? SigningSecretName : null,
                EncryptionKeySecretName = useEncryptionSecret ? EncryptionSecretName : null,
            });
            await siteService.UpdateSiteSettingsAsync(site);

            scope.ServiceProvider.GetRequiredService<IShellReleaseManager>().RequestRelease();
        });

    private static Secret CreateKeySecret(bool useRsaKey)
    {
        using var algorithm = RSA.Create(2048);

        if (useRsaKey)
        {
            return new RsaKeySecret
            {
                PublicKey = Convert.ToBase64String(algorithm.ExportRSAPublicKey()),
                PrivateKey = Convert.ToBase64String(algorithm.ExportRSAPrivateKey()),
                IncludesPrivateKey = true,
            };
        }

        var request = new CertificateRequest("CN=localhost", algorithm, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(30));

        return X509Secret.FromPem(certificate.ExportCertificatePem(), algorithm.ExportPkcs8PrivateKeyPem());
    }

    private static async Task<string> RequestAccessTokenAsync(SiteContext context)
    {
        var request = HttpRequestHelper.CreatePostMessage("connect/token", new Dictionary<string, string>
        {
            { "client_id", ClientId },
            { "client_secret", ClientSecret },
            { "grant_type", "client_credentials" },
            { "scope", ScopeName },
        });

        var response = await context.Client.SendAsync(request, CancellationToken.None);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonObject>(CancellationToken.None);

        return payload["access_token"].GetValue<string>();
    }

    private static async Task<HttpStatusCode> CallApiWithoutPermissionsAsync(SiteContext context, string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/content/missing");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await context.Client.SendAsync(request, CancellationToken.None);

        return response.StatusCode;
    }
}
