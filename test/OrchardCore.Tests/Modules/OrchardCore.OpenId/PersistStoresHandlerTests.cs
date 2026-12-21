using System.Text.Json.Nodes;
using OpenIddict.Server;
using OrchardCore.OpenId.Handlers;
using OrchardCore.OpenId.YesSql.Indexes;
using OrchardCore.OpenId.YesSql.Models;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.Modules.OrchardCore.Users;
using static OpenIddict.Server.AspNetCore.OpenIddictServerAspNetCoreHandlers;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace OrchardCore.Tests.Modules.OrchardCore.OpenId;

public sealed class PersistStoresHandlerTests
{
    [Fact]
    public async Task HandleAsync_RevocationResponse_CommitsSession()
    {
        var session = new Mock<YesSql.ISession>();
        var handler = new PersistStoresHandler(session.Object);

        await handler.HandleAsync(new ApplyRevocationResponseContext(new OpenIddictServerTransaction()));

        session.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void RevocationDescriptor_Order_IsBeforeHttpResponseCodeIsAttached()
    {
        Assert.Equal(typeof(ApplyRevocationResponseContext), PersistStoresHandler.RevocationDescriptor.ContextType);
        Assert.True(PersistStoresHandler.RevocationDescriptor.Order < AttachHttpResponseCode<ApplyRevocationResponseContext>.Descriptor.Order);
    }

    [Fact]
    public async Task Revoke_AccessToken_IsCommittedWhenResponseIsReturned()
    {
        var context = new SiteContext();

        await context.InitializeAsync();

        const string clientId = "revocation-client";
        const string clientSecret = "ClientSecret01_";

        var recipe = new JsonObject
        {
            ["steps"] = new JsonArray
            {
                new JsonObject
                {
                    { "name", "Feature" },
                    { "enable", new JsonArray(
                        "OrchardCore.Users",
                        "OrchardCore.OpenId.Server",
                        "OrchardCore.OpenId.Validation",
                        "OrchardCore.OpenId") },
                },
                new JsonObject
                {
                    { "name", "OpenIdServerSettings" },
                    { "EnableTokenEndpoint", true },
                    { "EnableRevocationEndpoint", true },
                    { "AllowClientCredentialsFlow", true },
                },
                new JsonObject
                {
                    { "name", "OpenIdApplication" },
                    { "ClientId", clientId },
                    { "ClientSecret", clientSecret },
                    { "DisplayName", "Revocation Test Application" },
                    { "Type", "confidential" },
                    { "AllowClientCredentialsFlow", true },
                    { "AllowRevocationEndpoint", true },
                },
            },
        };

        await RecipeHelpers.RunRecipeAsync(context, recipe);

        var tokenResponse = await context.Client.SendAsync(HttpRequestHelper.CreatePostMessage("connect/token", new Dictionary<string, string>
        {
            { "client_id", clientId },
            { "client_secret", clientSecret },
            { "grant_type", "client_credentials" },
        }), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);

        var tokenPayload = JsonNode.Parse(await tokenResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var accessToken = tokenPayload["access_token"]?.GetValue<string>();

        Assert.False(string.IsNullOrEmpty(accessToken));

        var revokeResponse = await context.Client.SendAsync(HttpRequestHelper.CreatePostMessage("connect/revoke", new Dictionary<string, string>
        {
            { "client_id", clientId },
            { "client_secret", clientSecret },
            { "token", accessToken },
            { "token_type_hint", "access_token" },
        }), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var session = scope.ServiceProvider.GetRequiredService<YesSql.ISession>();

            var tokens = await session.Query<OpenIdToken, OpenIdTokenIndex>(collection: OpenIdToken.OpenIdCollection).ListAsync();

            Assert.NotEmpty(tokens);
            Assert.All(tokens, token => Assert.Equal(OpenIddictConstants.Statuses.Revoked, token.Status));
        });
    }
}
