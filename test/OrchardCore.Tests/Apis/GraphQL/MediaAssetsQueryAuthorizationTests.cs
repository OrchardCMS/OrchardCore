using GraphQL;
using GraphQL.Execution;
using GraphQL.Types;
using OrchardCore.Apis.GraphQL;
using OrchardCore.ContentManagement.GraphQL.Options;
using OrchardCore.Environment.Shell;
using OrchardCore.FileStorage;
using OrchardCore.Media;
using OrchardCore.Media.GraphQL;
using OrchardCore.Media.Services;
using OrchardCore.Security;
using OrchardCore.Security.Permissions;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.Apis.GraphQL;

public class MediaAssetsQueryAuthorizationTests
{
    private const string RootFile = "root.txt";
    private const string PublicFile = "public/public.txt";
    private const string PrivateFile = "private/nested/private.txt";
    private const string UserFile = "_Users/someone/user.txt";
    private const string UsersFolderFile = "_Users/misplaced.txt";
    private const string AttachedFile = "mediafields/BlogPost/unknown/attached.txt";

    private static readonly string[] s_files = [RootFile, PublicFile, PrivateFile, UserFile, UsersFolderFile, AttachedFile];

    [Fact]
    public async Task MediaAssets_SecureMediaWithoutViewPermission_ReturnsNothing()
    {
        using var context = await CreateContextAsync(secureMedia: true);

        Assert.Empty(await QueryAllAsync(context));
        Assert.Empty(await QueryAsync(context, "private/nested"));
        Assert.Empty(await QueryAsync(context, "_Users/someone"));
        Assert.Empty(await QueryAsync(context, "mediafields/BlogPost/unknown"));
        Assert.Empty(await QueryAsync(context, "public/../private/nested"));
    }

    [Fact]
    public async Task MediaAssets_SecureMediaWithViewPermission_ReturnsMediaLibraryFiles()
    {
        using var context = await CreateContextAsync(secureMedia: true, MediaPermissions.ViewMedia);

        var names = await QueryAllAsync(context);

        Assert.Contains("root.txt", names);
        Assert.Contains("public.txt", names);
        Assert.Contains("private.txt", names);
    }

    [Fact]
    public async Task MediaAssets_SecureMedia_AuthorizesEachFolderOnce()
    {
        // The users folder can be viewed by any user with own media, but not the file that is directly in it.
        string[] viewablePaths = [string.Empty, "public", "_Users"];
        string[] files = [.. s_files, "public/second.txt", "private/nested/second.txt"];
        var authorizedPaths = new List<string>();

        var fileStore = new Mock<IMediaFileStore>();
        fileStore
            .Setup(store => store.GetDirectoryContentAsync(It.IsAny<string>(), true))
            .Returns(files.Select(CreateFileEntry).ToAsyncEnumerable());

        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync((ClaimsPrincipal _, object resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            {
                Assert.Equal(MediaPermissions.ViewMedia, Assert.IsType<PermissionRequirement>(Assert.Single(requirements)).Permission);

                var path = Assert.IsType<string>(resource);
                authorizedPaths.Add(path);

                return viewablePaths.Contains(path) ? AuthorizationResult.Success() : AuthorizationResult.Failed();
            });

        var services = new ServiceCollection();
        services.AddOptions<MediaOptions>().Configure(options => options.AssetsUsersFolder = "_Users");
        services.AddSingleton(fileStore.Object);
        services.AddSingleton(authorizationService.Object);
        services.AddSingleton<SecureMediaMarker>();

        var schema = new Schema { Query = new ObjectGraphType() };
        var localizer = new Mock<IStringLocalizer<MediaAssetQuery>>();
        localizer.Setup(l => l[It.IsAny<string>()]).Returns((string text) => new LocalizedString(text, text));
        await new MediaAssetQuery(localizer.Object, Options.Create(new GraphQLContentOptions())).BuildAsync(schema);

        var result = await Assert.Single(schema.Query.Fields).Resolver.ResolveAsync(new ResolveFieldContext
        {
            RequestServices = services.BuildServiceProvider(),
            User = new ClaimsPrincipal(new ClaimsIdentity()),
            UserContext = new GraphQLUserContext(),
            CancellationToken = TestContext.Current.CancellationToken,
            Arguments = new Dictionary<string, ArgumentValue>
            {
                ["includeSubDirectories"] = new ArgumentValue(true, ArgumentSource.Literal),
            },
        });

        Assert.Equal(
            [RootFile, PublicFile, "public/second.txt"],
            Assert.IsAssignableFrom<IEnumerable<IFileStoreEntry>>(result).Select(entry => entry.Path));

        Assert.Equal(
            [string.Empty, "public", "private/nested", "_Users/someone", UsersFolderFile, "mediafields/BlogPost/unknown"],
            authorizedPaths);
    }

    [Fact]
    public async Task MediaAssets_WithoutSecureMedia_HidesReservedFoldersOnly()
    {
        using var context = await CreateContextAsync(secureMedia: false);

        var names = await QueryAllAsync(context);

        Assert.Contains("root.txt", names);
        Assert.Contains("public.txt", names);
        Assert.Contains("private.txt", names);
        Assert.DoesNotContain("someone", names);
        Assert.DoesNotContain("user.txt", names);
        Assert.DoesNotContain("misplaced.txt", names);
        Assert.DoesNotContain("mediafields", names);
        Assert.DoesNotContain("attached.txt", names);
        Assert.Empty(await QueryAsync(context, "_users/someone"));
        Assert.Empty(await QueryAsync(context, "public/../mediafields/BlogPost/unknown"));
    }

    [Fact]
    public async Task MediaAssets_WithoutSecureMediaAndManagePermission_ReturnsEveryFile()
    {
        using var context = await CreateContextAsync(secureMedia: false, MediaPermissions.ManageMediaFolder);

        var names = await QueryAllAsync(context);

        Assert.All(s_files, file => Assert.Contains(Path.GetFileName(file), names));
    }

    private static async Task<SiteContext> CreateContextAsync(bool secureMedia, params Permission[] permissions)
    {
        var context = new SiteContext()
            .WithRecipe("Blog")
            .WithPermissionsContext(new PermissionsContext
            {
                UsePermissionsContext = true,
                AuthorizedPermissions = [GraphQLPermissions.ExecuteGraphQL, .. permissions],
            });

        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var fileStore = scope.ServiceProvider.GetRequiredService<IMediaFileStore>();

            foreach (var file in s_files)
            {
                using var stream = new MemoryStream([1, 2, 3]);
                await fileStore.CreateFileFromStreamAsync(file, stream);
            }

            if (secureMedia)
            {
                var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
                var feature = Assert.Single(await featuresManager.GetAvailableFeaturesAsync(), feature => feature.Id == "OrchardCore.Media.Security");

                await featuresManager.EnableFeaturesAsync([feature], force: true);
            }
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        return context;
    }

    private static IFileStoreEntry CreateFileEntry(string path)
    {
        var entry = new Mock<IFileStoreEntry>();
        entry.SetupGet(e => e.Path).Returns(path);

        return entry.Object;
    }

    private static Task<string[]> QueryAllAsync(SiteContext context)
    {
        return QueryAsync(context, string.Empty, includeSubDirectories: true);
    }

    private static async Task<string[]> QueryAsync(SiteContext context, string path, bool includeSubDirectories = false)
    {
        var result = await context.GraphQLClient.Content
            .Query($"mediaAssets(path: \"{path}\", includeSubDirectories: {(includeSubDirectories ? "true" : "false")}) {{ name path }}");

        return result["data"]["mediaAssets"].AsArray().Select(node => node["name"].ToString()).ToArray();
    }
}
