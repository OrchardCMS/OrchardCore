using System.Text.Json.Nodes;
using OrchardCore.Media;
using OrchardCore.Tests.Apis.Context;
using OrchardCore.Users;
using OrchardCore.Users.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists;

public class RemotePublishingMediaTests
{
    private const string Password = "test@OC!123";

    [Theory]
    [InlineData(true, "remote/photo.png", true)]
    [InlineData(true, "remote/PHOTO.PNG", true)]
    [InlineData(true, "remote\\photo.png", true)]
    [InlineData(true, "remote/page.html", false)]
    [InlineData(true, "remote/noextension", false)]
    [InlineData(true, "remote/../photo.png", false)]
    [InlineData(true, "", false)]
    [InlineData(false, "remote/photo.png", false)]
    [InlineData(false, "photo.png", false)]
    public async Task NewMediaObject_UploadsOnlyAllowedFilesOfAuthorizedUsers(bool canManageMedia, string name, bool isUploaded)
    {
        using var context = new SiteContext()
            .WithPermissionsContext(new PermissionsContext
            {
                UsePermissionsContext = true,
                AuthorizedPermissions = canManageMedia ? [MediaPermissions.ManageMediaFolder] : [],
            });

        await context.InitializeAsync();
        await RecipeHelpers.RunRecipeAsync(context, new JsonObject
        {
            ["steps"] = new JsonArray
            {
                new JsonObject
                {
                    { "name", "feature" },
                    { "enable", new JsonArray("OrchardCore.RemotePublishing") },
                },
            },
        });

        await context.UsingTenantScopeAsync(async scope =>
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IUser>>();
            var result = await userManager.CreateAsync(new User
            {
                UserName = "remote-user",
                Email = "remote-user@orchardcore.com",
                EmailConfirmed = true,
                IsEnabled = true,
            }, Password);

            Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(error => error.Description)));
        });

        var response = await NewMediaObjectAsync(context, name);

        Assert.Equal(isUploaded, !response.Contains("<fault>"));

        await context.UsingTenantScopeAsync(async scope =>
        {
            var mediaFileStore = scope.ServiceProvider.GetRequiredService<IMediaFileStore>();
            var fileName = name.Split('/', '\\')[^1];

            Assert.Equal(isUploaded, await mediaFileStore.GetFileInfoAsync("remote/" + fileName) is not null);

            if (!isUploaded && fileName.Length > 0)
            {
                Assert.Null(await mediaFileStore.GetFileInfoAsync(fileName));
            }
        });
    }

    private static async Task<string> NewMediaObjectAsync(SiteContext context, string name)
    {
        static XElement Param(string type, object value)
        {
            return new XElement("param", new XElement("value", new XElement(type, value)));
        }

        static XElement Member(string name, string type, string value)
        {
            return new XElement("member", new XElement("name", name), new XElement("value", new XElement(type, value)));
        }

        var call = new XElement("methodCall",
            new XElement("methodName", "metaWeblog.newMediaObject"),
            new XElement("params",
                Param("string", "blog"),
                Param("string", "remote-user"),
                Param("string", Password),
                Param("struct", new[]
                {
                    Member("name", "string", name),
                    Member("type", "string", "image/png"),
                    Member("bits", "base64", Convert.ToBase64String("content"u8)),
                })));

        using var content = new StringContent(call.ToString(), Encoding.UTF8, "text/xml");
        var response = await context.Client.PostAsync("xmlrpc", content, TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }
}
