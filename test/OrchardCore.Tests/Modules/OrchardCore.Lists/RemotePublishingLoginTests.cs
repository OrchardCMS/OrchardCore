using System.Text.Json;
using System.Text.Json.Nodes;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Users;
using OrchardCore.Users.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists;

public class RemotePublishingLoginTests
{
    private const string UserName = "remote-author";
    private const string Password = "test@OC!123";

    [Fact]
    public async Task GetUsersBlogs_EnabledUser_ReturnsBlogs()
    {
        using var context = await GetSiteContextAsync();
        await CreateUserAsync(context);

        var response = await GetUsersBlogsAsync(context, Password);

        Assert.DoesNotContain("<fault>", response);
        Assert.Contains("blogid", response);
    }

    [Fact]
    public async Task GetUsersBlogs_DisabledUser_IsRefused()
    {
        using var context = await GetSiteContextAsync();
        await CreateUserAsync(context, user => user.IsEnabled = false);

        Assert.Contains("<fault>", await GetUsersBlogsAsync(context, Password));
    }

    [Fact]
    public async Task GetUsersBlogs_LockedOutUser_IsRefused()
    {
        using var context = await GetSiteContextAsync();
        await CreateUserAsync(context, user =>
        {
            user.IsLockoutEnabled = true;
            user.LockoutEndUtc = DateTime.UtcNow.AddHours(1);
        });

        Assert.Contains("<fault>", await GetUsersBlogsAsync(context, Password));
    }

    [Fact]
    public async Task GetUsersBlogs_WrongPasswords_LockTheUserOut()
    {
        using var context = await GetSiteContextAsync();
        await CreateUserAsync(context, user => user.IsLockoutEnabled = true);

        for (var i = 0; i < 10; i++)
        {
            Assert.Contains("<fault>", await GetUsersBlogsAsync(context, "wrong"));
        }

        await context.UsingTenantScopeAsync(async scope =>
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();

            Assert.True(await userManager.IsLockedOutAsync(await userManager.FindByNameAsync(UserName)));
        });
    }

    [Fact]
    public async Task GetUsersBlogs_LocalLoginDisabled_IsRefused()
    {
        using var context = await GetSiteContextAsync(new LoginSettings { DisableLocalLogin = true });
        await CreateUserAsync(context);

        Assert.Contains("<fault>", await GetUsersBlogsAsync(context, Password));
    }

    private static async Task<SiteContext> GetSiteContextAsync(LoginSettings loginSettings = null)
    {
        var context = new SiteContext();
        await context.InitializeAsync();

        await RecipeHelpers.RunRecipeAsync(context, new JsonObject
        {
            ["steps"] = new JsonArray
            {
                new JsonObject
                {
                    { "name", "settings" },
                    { nameof(LoginSettings), JsonSerializer.SerializeToNode(loginSettings ?? new LoginSettings()) },
                },
                new JsonObject
                {
                    { "name", "feature" },
                    { "enable", new JsonArray("OrchardCore.RemotePublishing") },
                },
            },
        });

        return context;
    }

    private static Task CreateUserAsync(SiteContext context, Action<User> configure = null)
        => context.UsingTenantScopeAsync(async scope =>
        {
            var user = new User
            {
                UserName = UserName,
                Email = "author@orchardcore.com",
                EmailConfirmed = true,
                IsEnabled = true,
                RoleNames = ["Administrator"],
            };

            configure?.Invoke(user);

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();
            var result = await userManager.CreateAsync(user, Password);

            Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));
        });

    private static async Task<string> GetUsersBlogsAsync(SiteContext context, string password)
    {
        var call = new XElement("methodCall",
            new XElement("methodName", "blogger.getUsersBlogs"),
            new XElement("params",
                new[] { "app", UserName, password }
                    .Select(value => new XElement("param", new XElement("value", new XElement("string", value))))));

        using var content = new StringContent(call.ToString(), Encoding.UTF8, "text/xml");
        var response = await context.Client.PostAsync("xmlrpc", content, TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }
}
