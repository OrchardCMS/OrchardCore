using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Zones;
using OrchardCore.FileStorage;
using OrchardCore.FileStorage.FileSystem;
using OrchardCore.Media;
using OrchardCore.Media.Core;
using OrchardCore.Media.Drivers;
using OrchardCore.Media.Fields;
using OrchardCore.Media.Handlers;
using OrchardCore.Media.Services;
using OrchardCore.Media.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.Media;

public class AttachedMediaFieldFileServiceTests
{
    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_PathOutsideOwnTempAndContentItemFolder_DoesNotMoveFile()
    {
        // An attacker edits a content item they can edit (e.g. as an Author) and supplies a Paths
        // entry that points at another content item's already-attached file, hoping it gets
        // relocated into their own content item's folder (exfiltration) or deleted.
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var victimContentItem = new ContentItem { ContentType = "Page", ContentItemId = "victim" };
        var attackerContentItem = new ContentItem { ContentType = "Page", ContentItemId = "attacker" };

        var service = testContext.CreateService();
        var victimPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(victimContentItem), "secret.pdf");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = victimPath, IsNew = false, IsRemoved = false },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, attackerContentItem);

        // The file must be left untouched: neither moved into the attacker's folder nor deleted, and the path is not kept.
        Assert.Empty(items);
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(victimPath));
        Assert.Empty(await testContext.FileStore.GetDirectoryContentAsync(service.GetContentItemFolder(attackerContentItem)).ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_PathInOwnTempFolder_MovesFileToContentItemFolder()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var contentItem = new ContentItem { ContentType = "Page", ContentItemId = "owner" };
        var service = testContext.CreateService();

        var tempPath = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "upload.png");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = tempPath, IsNew = true, IsRemoved = false },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, contentItem);

        // Legitimate case: the file was in the caller's own temp folder, so it should be moved
        // into the content item's attached-media folder.
        Assert.StartsWith(service.GetContentItemFolder(contentItem), items[0].Path, StringComparison.Ordinal);
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(tempPath));
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(items[0].Path));
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_PercentNamedFileInOwnTempFolder_MovesFileToContentItemFolder()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var contentItem = new ContentItem { ContentType = "Page", ContentItemId = "owner" };
        var service = testContext.CreateService();

        var tempPath = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "100%25off.jpg");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = tempPath, IsNew = true, IsRemoved = false },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, contentItem);

        // The percent sequence is part of the file name, it must not be unescaped when the path is resolved.
        var item = Assert.Single(items);
        Assert.StartsWith(service.GetContentItemFolder(contentItem) + "/", item.Path, StringComparison.Ordinal);
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(tempPath));
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(item.Path));
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_RemovedPercentNamedFileInOwnTempFolder_DeletesFile()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var contentItem = new ContentItem { ContentType = "Page", ContentItemId = "owner" };

        var tempPath = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "100%25off.jpg");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = tempPath, IsNew = true, IsRemoved = true },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, contentItem);

        Assert.Null(await testContext.FileStore.GetFileInfoAsync(tempPath));
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_RemovedPathOutsideOwnTempFolder_DoesNotDeleteFile()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var victimContentItem = new ContentItem { ContentType = "Page", ContentItemId = "victim" };
        var attackerContentItem = new ContentItem { ContentType = "Page", ContentItemId = "attacker" };

        var victimPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(victimContentItem), "secret.pdf");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = victimPath, IsNew = true, IsRemoved = true },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, attackerContentItem);

        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(victimPath));
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_RemovedPathInOwnTempFolder_DeletesFile()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var contentItem = new ContentItem { ContentType = "Page", ContentItemId = "owner" };

        var tempPath = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "upload.png");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = tempPath, IsNew = true, IsRemoved = true },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, contentItem);

        Assert.Null(await testContext.FileStore.GetFileInfoAsync(tempPath));
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_PathOutsideOwnTempAndContentItemFolder_LogsWarning()
    {
        // A rejected, client-supplied path has no legitimate explanation - it should be logged
        // so an administrator can notice a probing/exploitation attempt.
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var victimContentItem = new ContentItem { ContentType = "Page", ContentItemId = "victim" };
        var attackerContentItem = new ContentItem { ContentType = "Page", ContentItemId = "attacker" };

        var logger = new Mock<ILogger<AttachedMediaFieldFileService>>();
        var service = testContext.CreateService(logger.Object);
        var victimPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(victimContentItem), "secret.pdf");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = victimPath, IsNew = false, IsRemoved = false },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, attackerContentItem);

        logger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                null,
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_RejectedPathAmongValidPaths_KeepsOnlyValidItems()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var victimContentItem = new ContentItem { ContentType = "Page", ContentItemId = "victim" };
        var contentItem = new ContentItem { ContentType = "Page", ContentItemId = "owner" };

        var service = testContext.CreateService();
        var victimPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(victimContentItem), "secret.pdf");
        var tempPath = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "upload.png");

        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = victimPath, IsNew = false, IsRemoved = false },
            new() { Path = tempPath, IsNew = true, IsRemoved = false },
        };

        await service.HandleFilesOnFieldUpdateAsync(items, contentItem);

        var item = Assert.Single(items);
        Assert.StartsWith(service.GetContentItemFolder(contentItem) + "/", item.Path, StringComparison.Ordinal);
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(victimPath));
    }

    [Fact]
    public async Task CopyFilesAsync_PathInSourceFolder_CopiesFileToCloneFolder()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var sourceContentItem = new ContentItem { ContentType = "Page", ContentItemId = "source" };
        var cloneContentItem = new ContentItem { ContentType = "Page", ContentItemId = "clone" };

        var service = testContext.CreateService();
        var sourcePath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(sourceContentItem), "own.pdf");

        var paths = await service.CopyFilesAsync([sourcePath], sourceContentItem, cloneContentItem);

        var path = Assert.Single(paths);
        Assert.Equal(testContext.FileStore.Combine(service.GetContentItemFolder(cloneContentItem), "own.pdf"), path);
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(path));
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(sourcePath));
    }

    [Theory]
    [InlineData("mediafields/Page/victim/secret.pdf")]
    [InlineData("mediafields/Page/source/../victim/secret.pdf")]
    [InlineData("mediafields/Page/source-other/secret.pdf")]
    [InlineData("mediafields/temp/someone/secret.pdf")]
    [InlineData("_users/someone/secret.pdf")]
    [InlineData("library/secret.pdf")]
    public async Task CopyFilesAsync_PathOutsideSourceFolder_DropsPathAndDoesNotCopy(string foreignPath)
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var sourceContentItem = new ContentItem { ContentType = "Page", ContentItemId = "source" };
        var cloneContentItem = new ContentItem { ContentType = "Page", ContentItemId = "clone" };

        var service = testContext.CreateService();
        var sourcePath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(sourceContentItem), "own.pdf");
        await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "victim" }), "secret.pdf");
        await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "source-other" }), "secret.pdf");
        await testContext.CreateAttachedFileAsync("mediafields/temp/someone", "secret.pdf");
        await testContext.CreateAttachedFileAsync("_users/someone", "secret.pdf");
        await testContext.CreateAttachedFileAsync("library", "secret.pdf");

        var paths = await service.CopyFilesAsync([foreignPath, sourcePath], sourceContentItem, cloneContentItem);

        var path = Assert.Single(paths);
        Assert.Equal(testContext.FileStore.Combine(service.GetContentItemFolder(cloneContentItem), "own.pdf"), path);
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(testContext.FileStore.Combine(service.GetContentItemFolder(cloneContentItem), "secret.pdf")));
    }

    [Fact]
    public async Task CopyFilesAsync_PercentEncodedDotSegments_DoesNotCopyFileOutsideSourceFolder()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var sourceContentItem = new ContentItem { ContentType = "Page", ContentItemId = "source" };
        var cloneContentItem = new ContentItem { ContentType = "Page", ContentItemId = "clone" };

        var service = testContext.CreateService();
        await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "victim" }), "secret.pdf");

        // '%2e%2e' is a literal folder name in the source folder, which doesn't exist, not a parent folder.
        var encodedPath = "mediafields/Page/source/%2e%2e/victim/secret.pdf";
        var paths = await service.CopyFilesAsync([encodedPath], sourceContentItem, cloneContentItem);

        Assert.Equal(new[] { encodedPath }, paths);
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(testContext.FileStore.Combine(service.GetContentItemFolder(cloneContentItem), "secret.pdf")));
    }

    [Fact]
    public async Task CopyContentItemFilesAsync_PathOutsideSourceFolder_ReportsDroppedIndex()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var sourceContentItem = new ContentItem { ContentType = "Page", ContentItemId = "source" };
        var cloneContentItem = new ContentItem { ContentType = "Page", ContentItemId = "clone" };

        var service = testContext.CreateService();
        var sourcePath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(sourceContentItem), "own.pdf");
        var victimPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "victim" }), "secret.pdf");

        var (paths, dropped) = await service.CopyContentItemFilesAsync([sourcePath, victimPath], sourceContentItem, cloneContentItem);

        Assert.Equal(2, paths.Length);
        Assert.Equal(new[] { false, true }, dropped);
    }

    [Fact]
    public async Task CopyFilesAsync_PathOutsideSourceFolder_LogsWarning()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var sourceContentItem = new ContentItem { ContentType = "Page", ContentItemId = "source" };
        var cloneContentItem = new ContentItem { ContentType = "Page", ContentItemId = "clone" };

        var logger = new Mock<ILogger<AttachedMediaFieldFileService>>();
        var service = testContext.CreateService(logger.Object);
        var victimPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "victim" }), "secret.pdf");

        await service.CopyFilesAsync([victimPath], sourceContentItem, cloneContentItem);

        logger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                null,
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ClonedAsync_PathOutsideSourceFolder_DropsPathAndAlignedValues()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var sourceFolder = service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "source" });
        var ownPath = await testContext.CreateAttachedFileAsync(sourceFolder, "own.pdf");
        var victimPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "victim" }), "secret.pdf");

        var source = CreatePageWithAttachment("source", [victimPath, ownPath]);
        var clone = CreatePageWithAttachment("clone", [victimPath, ownPath]);
        var field = source.Get<ContentPart>("Page").Get<MediaField>("Attachment");

        var context = new CloneContentFieldContext(source, clone)
        {
            ContentPartFieldDefinition = new ContentPartFieldDefinition(
                new ContentFieldDefinition(nameof(MediaField)),
                "Attachment",
                new JsonObject { [nameof(ContentPartFieldSettings)] = new JsonObject { [nameof(ContentPartFieldSettings.Editor)] = "Attached" } }),
        };

        await new AttachedMediaFieldHandler(service).ClonedAsync(context, field);

        var clonedField = clone.Get<ContentPart>("Page").Get<MediaField>("Attachment");
        var clonedPath = Assert.Single(clonedField.Paths);
        Assert.Equal(testContext.FileStore.Combine(service.GetContentItemFolder(clone), "own.pdf"), clonedPath);
        Assert.Equal(new[] { "own text" }, clonedField.MediaTexts);
        Assert.Equal(new[] { "own.pdf" }, clonedField.GetAttachedFileNames());
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(testContext.FileStore.Combine(service.GetContentItemFolder(clone), "secret.pdf")));
    }

    [Fact]
    public async Task ClonedAsync_LibraryPath_IsKeptWithoutCopyingTheFile()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var libraryPath = await testContext.CreateAttachedFileAsync("library", "photo.png");
        var ownPath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "source" }), "own.pdf");

        var source = CreatePageWithAttachment("source", [libraryPath, ownPath]);
        var clone = CreatePageWithAttachment("clone", [libraryPath, ownPath]);

        var context = new CloneContentFieldContext(source, clone)
        {
            ContentPartFieldDefinition = CreateAttachedFieldDefinition(),
        };

        await new AttachedMediaFieldHandler(service).ClonedAsync(context, source.Get<ContentPart>("Page").Get<MediaField>("Attachment"));

        var clonedField = clone.Get<ContentPart>("Page").Get<MediaField>("Attachment");
        Assert.Equal(new[] { libraryPath, testContext.FileStore.Combine(service.GetContentItemFolder(clone), "own.pdf") }, clonedField.Paths);
        Assert.Equal(2, clonedField.MediaTexts.Length);
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(testContext.FileStore.Combine(service.GetContentItemFolder(clone), "photo.png")));
    }

    [Fact]
    public async Task CopyFilesAsync_CloneOnly_CopiesTheFilesToTheClone()
    {
        // The overload of 3.0.1, to which modules pass the clone.
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var cloneContentItem = new ContentItem { ContentType = "Page", ContentItemId = "clone" };
        var service = testContext.CreateService();
        var sourcePath = await testContext.CreateAttachedFileAsync(service.GetContentItemFolder(new ContentItem { ContentType = "Page", ContentItemId = "source" }), "own.pdf");

        var paths = await service.CopyFilesAsync([sourcePath, "", "missing.pdf"], cloneContentItem);

        var clonedPath = testContext.FileStore.Combine(service.GetContentItemFolder(cloneContentItem), "own.pdf");
        Assert.Equal(new[] { clonedPath, "", "missing.pdf" }, paths);
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(clonedPath));
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(sourcePath));
    }

    [Fact]
    public async Task UpdateAsync_StoredLibraryPath_IsKept()
    {
        // The editor of the field was changed to 'Attached' after the path was stored.
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var libraryPath = await testContext.CreateAttachedFileAsync("library", "photo.png");
        var foreignPath = await testContext.CreateAttachedFileAsync("library", "other.png");
        var contentItem = new ContentItem { ContentType = "Page", ContentItemId = "page" };
        var field = new MediaField { Paths = [libraryPath] };

        await UpdateFieldAsync(service, field, contentItem, [libraryPath, foreignPath], new ModelStateDictionary());

        Assert.Equal(new[] { libraryPath }, field.Paths);
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(libraryPath));
    }

    [Fact]
    public async Task UpdateAsync_FormSubmittedAgainAfterValidationError_KeepsTheUpload()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var path = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "upload.png");

        // The content item is another one each time the form of a new content item is submitted.
        foreach (var contentItemId in new[] { "first", "second", "third" })
        {
            var contentItem = new ContentItem { ContentType = "Page", ContentItemId = contentItemId };
            var field = new MediaField();

            await UpdateFieldAsync(service, field, contentItem, [path], new ModelStateDictionary());

            path = Assert.Single(field.Paths);
            Assert.StartsWith(service.GetContentItemFolder(contentItem) + "/", path, StringComparison.Ordinal);
            Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(path));
        }
    }

    [Fact]
    public async Task HandleFilesOnFieldUpdateAsync_FileUploadedByAnotherUser_IsRejected()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var victimItems = new List<EditMediaFieldItemInfo>();
        var victimService = testContext.CreateService(userFolder: "victim");
        victimItems.Add(new() { Path = await testContext.CreateAttachedFileAsync(victimService.GetMediaFieldsTempSubFolder(), "secret.pdf"), IsNew = true });
        await victimService.HandleFilesOnFieldUpdateAsync(victimItems, new ContentItem { ContentType = "Page", ContentItemId = "victim" }, [], keepUploads: true);

        var victimPath = Assert.Single(victimItems).Path;
        var items = new List<EditMediaFieldItemInfo> { new() { Path = victimPath } };

        var service = testContext.CreateService(userFolder: "attacker");
        await service.HandleFilesOnFieldUpdateAsync(items, new ContentItem { ContentType = "Page", ContentItemId = "attacker" }, [], keepUploads: true);

        Assert.Empty(items);
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(victimPath));
    }

    [Fact]
    public async Task DeleteUploadsAsync_KeptUploads_LeavesOnlyTheAttachedFile()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var tempFolder = service.GetMediaFieldsTempSubFolder();
        var items = new List<EditMediaFieldItemInfo>
        {
            new() { Path = await testContext.CreateAttachedFileAsync(tempFolder, "upload.png"), IsNew = true },
            new() { Path = await testContext.CreateAttachedFileAsync(tempFolder, "same-content.png"), IsNew = true },
        };

        var keptUploads = await service.HandleFilesOnFieldUpdateAsync(items, new ContentItem { ContentType = "Page", ContentItemId = "page" }, [], keepUploads: true);
        Assert.Single(keptUploads);

        await service.DeleteUploadsAsync(keptUploads);

        Assert.Empty(await testContext.FileStore.GetDirectoryContentAsync(tempFolder).ToListAsync(TestContext.Current.CancellationToken));
        Assert.All(items, item => Assert.StartsWith("mediafields/Page/page/", item.Path, StringComparison.Ordinal));
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(items[0].Path));
    }

    private static async Task UpdateFieldAsync(
        AttachedMediaFieldFileService service,
        MediaField field,
        ContentItem contentItem,
        string[] submittedPaths,
        ModelStateDictionary modelState)
    {
        var updater = new Mock<IUpdateModel>();
        updater.Setup(u => u.ModelState).Returns(modelState);
        updater
            .Setup(u => u.TryUpdateModelAsync(It.IsAny<EditMediaFieldViewModel>(), It.IsAny<string>(), It.IsAny<Expression<Func<EditMediaFieldViewModel, object>>[]>()))
            .Callback<EditMediaFieldViewModel, string, Expression<Func<EditMediaFieldViewModel, object>>[]>((model, _, _) =>
                model.Paths = JConvert.SerializeObject(submittedPaths.Select(path => new EditMediaFieldItemInfo { Path = path }), JOptions.CamelCase))
            .ReturnsAsync(true);

        var part = new ContentPart { ContentItem = contentItem };
        var driver = new MediaFieldDisplayDriver(service, Mock.Of<IStringLocalizer<MediaFieldDisplayDriver>>(), NullLogger<MediaFieldDisplayDriver>.Instance);
        var definition = CreateAttachedFieldDefinition();
        definition.PartDefinition = new ContentPartDefinition("Page");

        await driver.UpdateAsync(field, new UpdateFieldEditorContext(
            part,
            new ContentTypePartDefinition("Page", definition.PartDefinition, []),
            definition,
            new UpdateEditorContext(Mock.Of<IShape>(), string.Empty, true, string.Empty, Mock.Of<IShapeFactory>(), Mock.Of<IZoneHolding>(), updater.Object)));
    }

    private static ContentPartFieldDefinition CreateAttachedFieldDefinition()
        => new(
            new ContentFieldDefinition(nameof(MediaField)),
            "Attachment",
            new JsonObject { [nameof(ContentPartFieldSettings)] = new JsonObject { [nameof(ContentPartFieldSettings.Editor)] = "Attached" } });

    private static ContentItem CreatePageWithAttachment(string contentItemId, string[] paths)
    {
        var json = new JsonObject
        {
            [nameof(ContentItem.ContentItemId)] = contentItemId,
            [nameof(ContentItem.ContentType)] = "Page",
            ["Page"] = new JsonObject
            {
                ["Attachment"] = new JsonObject
                {
                    [nameof(MediaField.Paths)] = new JsonArray(paths.Select(p => (JsonNode)p).ToArray()),
                    [nameof(MediaField.MediaTexts)] = new JsonArray("victim text", "own text"),
                    ["AttachedFileNames"] = new JsonArray("secret.pdf", "own.pdf"),
                },
            },
        };

        return JConvert.DeserializeObject<ContentItem>(json.ToJsonString());
    }

    private sealed class AttachedMediaFixture : IDisposable
    {
        private readonly string _root;

        public IMediaFileStore FileStore { get; private init; }

        private AttachedMediaFixture(string root, IMediaFileStore fileStore)
        {
            _root = root;
            FileStore = fileStore;
        }

        public static Task<AttachedMediaFixture> CreateAsync()
        {
            var root = Directory.CreateTempSubdirectory("attached-media-field-tests").FullName;

            var store = new DefaultMediaFileStore(
                new FileSystemStore(root, NullLogger<FileSystemStore>.Instance),
                "/media", "", [], [],
                NullLogger<DefaultMediaFileStore>.Instance);

            return Task.FromResult(new AttachedMediaFixture(root, store));
        }

        public AttachedMediaFieldFileService CreateService(ILogger<AttachedMediaFieldFileService> logger = null, string userFolder = "me")
        {
            var httpContext = new DefaultHttpContext();
            var httpContextAccessor = new Mock<IHttpContextAccessor>();
            httpContextAccessor.Setup(a => a.HttpContext).Returns(httpContext);

            var userAssetFolderNameProvider = new Mock<IUserAssetFolderNameProvider>();
            userAssetFolderNameProvider.Setup(p => p.GetUserAssetFolderName(It.IsAny<ClaimsPrincipal>()))
                .Returns(userFolder);

            return new AttachedMediaFieldFileService(
                FileStore,
                httpContextAccessor.Object,
                userAssetFolderNameProvider.Object,
                logger ?? NullLogger<AttachedMediaFieldFileService>.Instance);
        }

        public async Task<string> CreateAttachedFileAsync(string folder, string fileName)
        {
            var path = FileStore.Combine(folder, fileName);
            await FileStore.TryCreateDirectoryAsync(folder);
            using var stream = new MemoryStream("content"u8.ToArray());
            return await FileStore.CreateFileFromStreamAsync(path, stream);
        }

        public void Dispose()
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
