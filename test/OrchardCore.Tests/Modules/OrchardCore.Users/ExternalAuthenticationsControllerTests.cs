using System.Security.Claims;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Tests.OrchardCore.Users;
using OrchardCore.Users;
using OrchardCore.Users.Models;
using OrchardCore.Users.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Users;

public class ExternalAuthenticationsControllerTests
{
    private const string UserName = "linked";
    private const string Email = "linked@example.com";
    private const string Password = "Password01_";
    private const string Provider = "TestProvider";

    [Fact]
    public async Task LinkExternalLogin_EnabledUser_LinksAndSignsIn()
    {
        // Arrange
        var context = await GetSiteContextAsync();
        var client = CreateClient(context);

        // Act
        var response = await LinkExternalLoginAsync(context, client);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(client.IsSignedIn());
        Assert.Single(await GetLoginsAsync(context));
    }

    [Theory]
    [InlineData(false, "Login")]
    [InlineData(true, "RegistrationPending")]
    public async Task LinkExternalLogin_DisabledUser_IsNotLinkedOrSignedIn(bool usersAreModerated, string expectedLocation)
    {
        // Arrange
        var context = await GetSiteContextAsync(options => options.UsersAreModerated = usersAreModerated, user => user.IsEnabled = false);
        var client = CreateClient(context);

        // Act
        var response = await LinkExternalLoginAsync(context, client);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(expectedLocation, response.Headers.Location.ToString());
        Assert.False(client.IsSignedIn());
        Assert.Empty(await GetLoginsAsync(context));
    }

    [Fact]
    public async Task LinkExternalLogin_UnconfirmedEmail_IsNotLinkedOrSignedIn()
    {
        // Arrange
        var context = await GetSiteContextAsync(options => options.UsersMustValidateEmail = true, user => user.EmailConfirmed = false);
        var client = CreateClient(context);

        // Act
        var response = await LinkExternalLoginAsync(context, client);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("ConfirmEmailSent", response.Headers.Location.ToString());
        Assert.False(client.IsSignedIn());
        Assert.Empty(await GetLoginsAsync(context));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LinkLoginCallback_SignedInUser_LinksOnlyWhenEnabled(bool isEnabled)
    {
        // Arrange
        var context = await GetSiteContextAsync();
        var client = CreateClient(context);

        await LinkExternalLoginAsync(context, client);
        Assert.True(client.IsSignedIn());

        await UpdateUserAsync(context, user =>
        {
            user.IsEnabled = isEnabled;
            user.LoginInfos.Clear();
        });

        await client.AddExternalCookieAsync(context);

        // Act
        var response = await client.Client.GetAsync("OrchardCore.Users/ExternalAuthentications/LinkLoginCallback", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(isEnabled ? 1 : 0, (await GetLoginsAsync(context)).Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CheckPasswordAsync_ValidPassword_SucceedsOnlyWhenEnabled(bool isEnabled)
    {
        var context = await GetSiteContextAsync(configureUser: user => user.IsEnabled = isEnabled);

        await context.UsingTenantScopeAsync(async scope =>
        {
            var membershipService = scope.ServiceProvider.GetRequiredService<IMembershipService>();

            Assert.Equal(isEnabled, await membershipService.CheckPasswordAsync(UserName, Password));
        });
    }

    private static async Task<HttpResponseMessage> LinkExternalLoginAsync(SiteContext context, TestClient client)
    {
        var loginPage = await client.Client.GetStringAsync("Login", TestContext.Current.CancellationToken);

        // The login page clears the external cookie, which a user gets after it from the provider.
        await client.AddExternalCookieAsync(context);

        return await client.Client.PostAsync("OrchardCore.Users/ExternalAuthentications/LinkExternalLogin", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = AntiForgeryHelper.ExtractAntiForgeryToken(loginPage),
            ["Password"] = Password,
        }), TestContext.Current.CancellationToken);
    }

    private static async Task<IList<UserLoginInfo>> GetLoginsAsync(SiteContext context)
    {
        IList<UserLoginInfo> logins = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();

            logins = await userManager.GetLoginsAsync(await userManager.FindByNameAsync(UserName));
        });

        return logins;
    }

    private static Task UpdateUserAsync(SiteContext context, Action<User> update)
    {
        return context.UsingTenantScopeAsync(async scope =>
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();
            var user = await userManager.FindByNameAsync(UserName) as User;

            update(user);

            Assert.True((await userManager.UpdateAsync(user)).Succeeded);
        });
    }

    private static TestClient CreateClient(SiteContext context)
    {
        var handler = new CookieContainerHandler();

        return new TestClient(SiteContext.Site.CreateDefaultClient(context.Client.BaseAddress, handler), handler.Container, context.TenantName);
    }

    private static async Task<SiteContext> GetSiteContextAsync(Action<RegistrationOptions> configure = null, Action<User> configureUser = null)
    {
        var context = new SiteContext();

        await context.InitializeAsync();

        await RecipeHelpers.RunRecipeAsync(context, new JsonObject
        {
            ["steps"] = new JsonArray
            {
                new JsonObject
                {
                    { "name", "feature" },
                    // The external authentication feature is only enabled as a dependency.
                    { "enable", new JsonArray(UserConstants.Features.UserRegistration, "OrchardCore.GitHub.Authentication") },
                },
            },
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            configure?.Invoke(scope.ServiceProvider.GetRequiredService<IOptionsMonitor<RegistrationOptions>>().CurrentValue);

            var user = new User { UserName = UserName, Email = Email, EmailConfirmed = true, IsEnabled = true };
            configureUser?.Invoke(user);

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();
            var result = await userManager.CreateAsync(user, Password);

            Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));
        });

        return context;
    }

    private sealed class TestClient
    {
        private readonly CookieContainer _cookies;
        private readonly string _tenantName;

        public TestClient(HttpClient client, CookieContainer cookies, string tenantName)
        {
            Client = client;
            _cookies = cookies;
            _tenantName = tenantName;
        }

        public HttpClient Client { get; }

        public bool IsSignedIn()
        {
            return !string.IsNullOrEmpty(_cookies.GetCookies(Client.BaseAddress)["orchauth_" + _tenantName]?.Value);
        }

        // Mirrors the cookie that the external provider issues once the user is authenticated.
        public Task AddExternalCookieAsync(SiteContext context)
        {
            return context.UsingTenantScopeAsync(async scope =>
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();
                var user = await userManager.FindByNameAsync(UserName);

                var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                    .Get(IdentityConstants.ExternalScheme);

                var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, "external-key"),
                    new Claim(ClaimTypes.Email, Email),
                ], IdentityConstants.ExternalScheme);

                var properties = new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(5) };
                properties.Items["LoginProvider"] = Provider;

                // The sign-in manager checks this value when the login is linked to the current user.
                properties.Items["XsrfId"] = await userManager.GetUserIdAsync(user);

                var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), properties, IdentityConstants.ExternalScheme);

                _cookies.Add(Client.BaseAddress, new Cookie(options.Cookie.Name, options.TicketDataFormat.Protect(ticket)) { Path = "/" });
            });
        }
    }
}
