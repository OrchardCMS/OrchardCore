using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.StaticFiles;
using OrchardCore.FileStorage;
using OrchardCore.Media;
using OrchardCore.Media.Events;
using OrchardCore.Media.Hubs;
using OrchardCore.Media.Realtime;
using OrchardCore.Media.Services;
using OrchardCore.Security;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public class MediaSignalRTests
{
    [Fact]
    public async Task MediaMovedAsync_SameFolder_SendsRenamedFile()
    {
        var messages = new List<(string Group, MediaChangedEvent Event)>();
        var handler = CreateHandler(messages);

        await handler.MediaMovedAsync(new MediaMoveContext { OldPath = "alpha/a.jpg", NewPath = "alpha/b.jpg" });

        var (group, message) = Assert.Single(messages);
        Assert.Equal("media-path:alpha", group);
        Assert.Equal("fileMoved", message.Action);
        Assert.Equal("alpha/a.jpg", message.Path);
        Assert.Equal("alpha/b.jpg", message.NewPath);
        Assert.Equal("alpha/b.jpg", message.Item.FilePath);
    }

    [Fact]
    public async Task MediaMovedAsync_OtherFolder_SendsToEachFolderWhatConcernsIt()
    {
        var messages = new List<(string Group, MediaChangedEvent Event)>();
        var handler = CreateHandler(messages);

        await handler.MediaMovedAsync(new MediaMoveContext { OldPath = "alpha/a.jpg", NewPath = "beta/b.jpg" });

        Assert.Equal(2, messages.Count);

        // The viewers of the source folder may not be allowed to access the other one.
        Assert.Equal("media-path:alpha", messages[0].Group);
        Assert.Equal("fileDeleted", messages[0].Event.Action);
        Assert.Equal("alpha/a.jpg", messages[0].Event.Path);
        Assert.Null(messages[0].Event.NewPath);
        Assert.Null(messages[0].Event.Item);

        Assert.Equal("media-path:beta", messages[1].Group);
        Assert.Equal("fileUploaded", messages[1].Event.Action);
        Assert.Equal("beta/b.jpg", messages[1].Event.Path);
        Assert.Equal("beta/b.jpg", messages[1].Event.Item.FilePath);
    }

    [Fact]
    public async Task MediaCopiedFileAsync_OtherFolder_SendsCopyToItsFolderOnly()
    {
        var messages = new List<(string Group, MediaChangedEvent Event)>();
        var handler = CreateHandler(messages);

        await handler.MediaCopiedFileAsync(new MediaMoveContext { OldPath = "alpha/a.jpg", NewPath = "beta/b.jpg" });

        var (group, message) = Assert.Single(messages);
        Assert.Equal("media-path:beta", group);
        Assert.Equal("beta/b.jpg", message.Path);
        Assert.Equal("beta/b.jpg", message.Item.FilePath);
    }

    [Theory]
    [InlineData("alpha", false, false, true)]
    [InlineData("", false, false, true)]
    [InlineData("", true, false, false)]
    [InlineData("", true, true, true)]
    public async Task SubscribePath_RootFolder_RequiresAccessToItsFiles(string path, bool secureMedia, bool canViewRootFiles, bool expected)
    {
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync((ClaimsPrincipal _, object _, IEnumerable<IAuthorizationRequirement> requirements) =>
                requirements.OfType<PermissionRequirement>().Single().Permission.Name == MediaPermissions.ManageMediaFolder.Name || canViewRootFiles
                    ? AuthorizationResult.Success()
                    : AuthorizationResult.Failed());

        var services = new ServiceCollection();
        if (secureMedia)
        {
            services.AddSingleton<SecureMediaMarker>();
        }

        var user = new ClaimsPrincipal(new ClaimsIdentity("Test"));
        var groups = new Mock<IGroupManager>();
        using var hub = new MediaHub(authorizationService.Object, services.BuildServiceProvider())
        {
            Context = Mock.Of<HubCallerContext>(context => context.ConnectionId == "connection" && context.User == user),
            Groups = groups.Object,
        };

        await hub.SubscribePath(path);

        groups.Verify(
            manager => manager.AddToGroupAsync("connection", "media-path:" + path, It.IsAny<CancellationToken>()),
            expected ? Times.Once : Times.Never);
    }

    private static MediaSignalREventHandler CreateHandler(List<(string Group, MediaChangedEvent Event)> messages)
    {
        var mediaFileStore = new Mock<IMediaFileStore>();
        mediaFileStore
            .Setup(store => store.GetFileInfoAsync(It.IsAny<string>()))
            .ReturnsAsync((string path) => Mock.Of<IFileStoreEntry>(entry => entry.Path == path && entry.Name == Path.GetFileName(path)));
        mediaFileStore
            .Setup(store => store.MapPathToPublicUrl(It.IsAny<string>()))
            .Returns((string path) => "/media/" + path);

        var fileVersionProvider = new Mock<IFileVersionProvider>();
        fileVersionProvider
            .Setup(provider => provider.AddFileVersionToPath(It.IsAny<PathString>(), It.IsAny<string>()))
            .Returns((PathString _, string path) => path);

        var clients = new Mock<IHubClients>();
        clients
            .Setup(hubClients => hubClients.Group(It.IsAny<string>()))
            .Returns((string group) =>
            {
                var proxy = new Mock<IClientProxy>();
                proxy
                    .Setup(client => client.SendCoreAsync("MediaChanged", It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
                    .Callback((string _, object[] args, CancellationToken _) => messages.Add((group, Assert.IsType<MediaChangedEvent>(args[0]))))
                    .Returns(Task.CompletedTask);

                return proxy.Object;
            });

        return new MediaSignalREventHandler(
            Mock.Of<IHubContext<MediaHub>>(context => context.Clients == clients.Object),
            new MediaChangeEventFactory(
                new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
                new FileExtensionContentTypeProvider(),
                fileVersionProvider.Object,
                new ServiceCollection().AddSingleton(mediaFileStore.Object).BuildServiceProvider()));
    }
}
