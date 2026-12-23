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
    public async Task UpdateAsync_StoredPathOutsideMediaRoot_DoesNotPreventSaving()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var libraryPath = await testContext.CreateAttachedFileAsync("library", "photo.png");
        var modelState = new ModelStateDictionary();
        var field = new MediaField { Paths = ["../../old/file.pdf", libraryPath] };

        // The user removed the path that can't be resolved.
        await UpdateFieldAsync(service, field, new ContentItem { ContentType = "Page", ContentItemId = "page" }, [libraryPath], modelState);

        Assert.True(modelState.IsValid);
        Assert.Equal(new[] { libraryPath }, field.Paths);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UpdateAsync_FormSubmittedAgainAfterValidationErrors_KeepsOnlyTheSavedFile(bool isRendered)
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var uploadPath = await testContext.CreateAttachedFileAsync(testContext.CreateService().GetMediaFieldsTempSubFolder(), "upload.png");

        // The content item is another one each time the form of a new content item is submitted.
        foreach (var contentItemId in new[] { "first", "second", "third" })
        {
            var service = testContext.CreateService();
            var attachedPath = Assert.Single(await UpdateFieldAsync(service, contentItemId, uploadPath));

            Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(attachedPath));

            if (isRendered)
            {
                Assert.Equal(uploadPath, await service.RestoreUploadAsync(attachedPath, isValid: false));
            }

            await service.RestoreUploadsAsync();

            Assert.Null(await testContext.FileStore.GetDirectoryInfoAsync("mediafields/Page/" + contentItemId));
            Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(uploadPath));
        }

        var savedPath = Assert.Single(await UpdateFieldAsync(testContext.CreateService(), "saved", uploadPath));

        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(savedPath));
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(uploadPath));
    }

    [Fact]
    public async Task UpdateAsync_SameFileInAnotherForm_KeepsTheUploadOfTheOtherForm()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var tempFolder = testContext.CreateService().GetMediaFieldsTempSubFolder();
        var firstUpload = await testContext.CreateAttachedFileAsync(tempFolder, "1-logo.png");
        var secondUpload = await testContext.CreateAttachedFileAsync(tempFolder, "2-logo.png");

        // The first form has a validation error, and the second one is saved.
        var firstService = testContext.CreateService();
        await UpdateFieldAsync(firstService, "first", firstUpload);
        await firstService.RestoreUploadsAsync();
        await UpdateFieldAsync(testContext.CreateService(), "second", secondUpload);

        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(firstUpload));
        Assert.Null(await testContext.FileStore.GetFileInfoAsync(secondUpload));
    }

    [Fact]
    public async Task UpdateAsync_SameFileTwiceInTheForm_KeepsBothItemsAfterValidationError()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var tempFolder = service.GetMediaFieldsTempSubFolder();
        var paths = await UpdateFieldAsync(
            service,
            "first",
            await testContext.CreateAttachedFileAsync(tempFolder, "1.png"),
            await testContext.CreateAttachedFileAsync(tempFolder, "2.png"));

        var renderedPaths = new List<string>();

        foreach (var path in paths)
        {
            renderedPaths.Add(await service.RestoreUploadAsync(path, isValid: false));
        }

        var savedPaths = await UpdateFieldAsync(testContext.CreateService(), "saved", [.. renderedPaths]);

        Assert.Equal(2, savedPaths.Length);

        foreach (var path in savedPaths)
        {
            Assert.StartsWith("mediafields/Page/saved/", path, StringComparison.Ordinal);
            Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(path));
        }
    }

    [Fact]
    public async Task RestoreUploadsAsync_FileAlreadyAttached_IsKept()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var tempFolder = testContext.CreateService().GetMediaFieldsTempSubFolder();
        var attachedPath = Assert.Single(await UpdateFieldAsync(testContext.CreateService(), "page", await testContext.CreateAttachedFileAsync(tempFolder, "1.png")));

        // The same file is uploaded again to the saved content item.
        var service = testContext.CreateService();
        await UpdateFieldAsync(service, "page", await testContext.CreateAttachedFileAsync(tempFolder, "2.png"));
        await service.RestoreUploadsAsync();

        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(attachedPath));
    }

    [Fact]
    public async Task RestoreUploadAsync_ValidForm_KeepsTheAttachedFile()
    {
        // E.g. publishing the content item was cancelled by a handler, which doesn't add a model error.
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var uploadPath = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "upload.png");
        var attachedPath = Assert.Single(await UpdateFieldAsync(service, "page", uploadPath));

        Assert.Equal(uploadPath, await service.RestoreUploadAsync(attachedPath, isValid: true));
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(uploadPath));
        Assert.NotNull(await testContext.FileStore.GetFileInfoAsync(attachedPath));
    }

    [Fact]
    public async Task RestoreUploadsAsync_FileStoreError_DoesNotThrow()
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var service = testContext.CreateService();
        var uploadPath = await testContext.CreateAttachedFileAsync(service.GetMediaFieldsTempSubFolder(), "upload.png");
        var attachedPath = Assert.Single(await UpdateFieldAsync(service, "page", uploadPath));

        // The file can't be moved back as it doesn't exist anymore.
        Assert.True(await testContext.FileStore.TryDeleteFileAsync(attachedPath));
        await service.RestoreUploadsAsync();

        Assert.Null(await service.RestoreUploadAsync(attachedPath, isValid: false));
    }

    private static async Task<string[]> UpdateFieldAsync(AttachedMediaFieldFileService service, string contentItemId, params string[] submittedPaths)
    {
        var field = new MediaField();

        await UpdateFieldAsync(service, field, new ContentItem { ContentType = "Page", ContentItemId = contentItemId }, submittedPaths, new ModelStateDictionary());

        return field.Paths;
    }

    [Theory]
    [InlineData("mediafields/Page/source", 1)]
    [InlineData("mediafields/Page/clone", 0)]
    [InlineData("library", 0)]
    public async Task CopyFilesAsync_CloneOnly_LogsWarningForTheFilesOfAnotherContentItem(string folder, int expectedWarnings)
    {
        using var testContext = await AttachedMediaFixture.CreateAsync();

        var logger = new Mock<ILogger<AttachedMediaFieldFileService>>();
        var service = testContext.CreateService(logger.Object);
        var path = await testContext.CreateAttachedFileAsync(folder, "own.pdf");

        await service.CopyFilesAsync([path], new ContentItem { ContentType = "Page", ContentItemId = "clone" });

        logger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                null,
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Exactly(expectedWarnings));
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

        public AttachedMediaFieldFileService CreateService(ILogger<AttachedMediaFieldFileService> logger = null)
        {
            var httpContext = new DefaultHttpContext();
            var httpContextAccessor = new Mock<IHttpContextAccessor>();
            httpContextAccessor.Setup(a => a.HttpContext).Returns(httpContext);

            var userAssetFolderNameProvider = new Mock<IUserAssetFolderNameProvider>();
            userAssetFolderNameProvider.Setup(p => p.GetUserAssetFolderName(It.IsAny<ClaimsPrincipal>()))
                .Returns("me");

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
