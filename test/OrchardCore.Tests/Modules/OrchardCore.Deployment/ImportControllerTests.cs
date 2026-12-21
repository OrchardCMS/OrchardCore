using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Deployment.Controllers;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.FileStorage;
using OrchardCore.Infrastructure;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Deployment;

public sealed class ImportControllerTests : IDisposable
{
    private readonly Mock<IDeploymentManager> _deploymentManager = new();
    private readonly Mock<IAuthorizationService> _authorization = new();
    private readonly Mock<IDisplayManager<ImportViewModel>> _displayManager = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly TestTempDirectoryProvider _tempDirectoryProvider = new();
    private readonly ImportController _controller;

    public ImportControllerTests()
    {
        _authorization
            .Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        _displayManager
            .Setup(d => d.BuildEditorAsync(It.IsAny<ImportViewModel>(), It.IsAny<IUpdateModel>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Mock.Of<IShape>());

        _displayManager
            .Setup(d => d.UpdateEditorAsync(It.IsAny<ImportViewModel>(), It.IsAny<IUpdateModel>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Mock.Of<IShape>());

        _controller = CreateController();
    }

    public void Dispose()
    {
        _tempDirectoryProvider.Dispose();
    }

    [Fact]
    public async Task Index_Get_Unauthorized_ReturnsForbid()
    {
        _authorization
            .Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Failed());

        var result = await _controller.Index();

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task Index_Get_DefaultsToJsonSource()
    {
        var result = await _controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ImportViewModel>(viewResult.Model);
        Assert.Equal(ImportSource.Json, model.Source);
        Assert.NotNull(model.Editor);
    }

    [Fact]
    public void Json_Get_RedirectsToIndex()
    {
        var result = _controller.Json();

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Index), redirectResult.ActionName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{invalid-json")]
    public async Task Index_Post_InvalidJson_ReturnsViewWithModelError(string json)
    {
        var model = new ImportViewModel
        {
            Source = ImportSource.Json,
            Json = json,
        };

        var result = await _controller.Index(model);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(model, viewResult.Model);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.Json), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_ValidJson_ImportsRecipeAndRedirects()
    {
        var recipeExistsDuringImport = false;
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .Callback<IFileProvider>(fp => recipeExistsDuringImport = fp.GetFileInfo("Recipe.json").Exists)
            .Returns(Task.CompletedTask);

        var model = new ImportViewModel
        {
            Source = ImportSource.Json,
            Json = """{"steps":[]}""",
        };

        var result = await _controller.Index(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Index), redirectResult.ActionName);
        Assert.True(recipeExistsDuringImport);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Once);
        _notifier.Verify(n => n.AddAsync(NotifyType.Success, It.IsAny<LocalizedHtmlString>()), Times.Once);
    }

    [Fact]
    public async Task Index_Post_Json_RecipeExecutionException_ReturnsViewWithModelError()
    {
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .ThrowsAsync(new RecipeExecutionException(new RecipeStepResult { StepName = "test", IsSuccessful = false, Errors = ["Step failed"] }));

        var model = new ImportViewModel
        {
            Source = ImportSource.Json,
            Json = """{"steps":[]}""",
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.Json), _controller.ModelState.Keys);
    }

    [Fact]
    public async Task Index_Post_File_MissingFile_ReturnsViewWithModelError()
    {
        var model = new ImportViewModel
        {
            Source = ImportSource.File,
            ImportedPackage = null,
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.ImportedPackage), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_File_UnsupportedExtension_ReturnsViewWithModelError()
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));
        var model = new ImportViewModel
        {
            Source = ImportSource.File,
            ImportedPackage = CreateFormFile(stream, "recipe.txt", "text/plain"),
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.ImportedPackage), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_File_ValidJsonFile_ImportsRecipeAndRedirects()
    {
        var recipeExistsDuringImport = false;
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .Callback<IFileProvider>(fp => recipeExistsDuringImport = fp.GetFileInfo("Recipe.json").Exists)
            .Returns(Task.CompletedTask);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""{"steps":[]}"""));
        var model = new ImportViewModel
        {
            Source = ImportSource.File,
            ImportedPackage = CreateFormFile(stream, "custom.json", "application/json"),
        };

        var result = await _controller.Index(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Index), redirectResult.ActionName);
        Assert.True(recipeExistsDuringImport);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{invalid-json")]
    public async Task Index_Post_File_InvalidJsonFile_ReturnsViewWithModelError(string json)
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var model = new ImportViewModel
        {
            Source = ImportSource.File,
            ImportedPackage = CreateFormFile(stream, "custom.json", "application/json"),
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.ImportedPackage), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_File_ValidZipFile_ExtractsAndImportsPackage()
    {
        var recipeExistsDuringImport = false;
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .Callback<IFileProvider>(fp => recipeExistsDuringImport = fp.GetFileInfo("Recipe.json").Exists)
            .Returns(Task.CompletedTask);

        await using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry("Recipe.json");
            await using var writer = new StreamWriter(entry.Open());
            await writer.WriteAsync("""{"steps":[]}""");
        }

        zipStream.Position = 0;

        var model = new ImportViewModel
        {
            Source = ImportSource.File,
            ImportedPackage = CreateFormFile(zipStream, "package.zip", "application/zip"),
        };

        var result = await _controller.Index(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Index), redirectResult.ActionName);
        Assert.True(recipeExistsDuringImport);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Once);
    }

    [Fact]
    public async Task Index_Post_File_RejectedByFileCreationService_ReturnsViewWithModelError()
    {
        var handler = new Mock<IFileEventHandler>();
        handler
            .Setup(h => h.CreatingAsync(It.IsAny<FileCreatingContext>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FileCreatingContext _, Stream stream, CancellationToken _) =>
                FileCreatingResult.Failed(stream, new ResultError { Message = new LocalizedString("Rejected", "File rejected.") }));

        var controller = CreateController(new FileCreationService([handler.Object]));

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""{"steps":[]}"""));
        var model = new ImportViewModel
        {
            Source = ImportSource.File,
            ImportedPackage = CreateFormFile(stream, "custom.json", "application/json"),
        };

        var result = await controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.ImportedPackage), controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_InvalidSourceEnum_ReturnsViewWithModelError()
    {
        var model = new ImportViewModel
        {
            Source = (ImportSource)99,
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.Source), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_InvalidSourceBinding_SkipsJsonValidation()
    {
        _controller.ModelState.AddModelError(nameof(ImportViewModel.Source), "The value is invalid.");

        var model = new ImportViewModel
        {
            Source = ImportSource.Json,
            Json = null,
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportViewModel.Source), _controller.ModelState.Keys);
        Assert.DoesNotContain(nameof(ImportViewModel.Json), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_UnexpectedException_ReturnsViewWithSummaryError()
    {
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure."));

        var model = new ImportViewModel
        {
            Source = ImportSource.Json,
            Json = """{"steps":[]}""",
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(string.Empty, _controller.ModelState.Keys);
        Assert.DoesNotContain(nameof(ImportViewModel.Json), _controller.ModelState.Keys);
    }

    private static FormFile CreateFormFile(MemoryStream stream, string fileName, string contentType)
        => new(stream, 0, stream.Length, nameof(ImportViewModel.ImportedPackage), fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType,
        };

    private ImportController CreateController(FileCreationService fileCreationService = null)
    {
        var stringLocalizer = new Mock<IStringLocalizer<ImportController>>();
        stringLocalizer.Setup(s => s[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        stringLocalizer.Setup(s => s[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] args) => new LocalizedString(key, string.Format(key, args)));

        var htmlLocalizer = new Mock<IHtmlLocalizer<ImportController>>();
        htmlLocalizer.Setup(h => h[It.IsAny<string>()]).Returns((string key) => new LocalizedHtmlString(key, key));

        return new ImportController(
            _deploymentManager.Object,
            _authorization.Object,
            fileCreationService ?? new FileCreationService([]),
            _tempDirectoryProvider,
            _displayManager.Object,
            Mock.Of<IUpdateModelAccessor>(),
            _notifier.Object,
            NullLogger<ImportController>.Instance,
            htmlLocalizer.Object,
            stringLocalizer.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
    }

    private sealed class TestTempDirectoryProvider : ITempDirectoryProvider, IDisposable
    {
        private readonly string _rootPath = Path.Combine(Path.GetTempPath(), $"oc-import-tests-{Guid.NewGuid():N}");

        public string GetRootDirectory()
        {
            Directory.CreateDirectory(_rootPath);
            return _rootPath;
        }

        public string GetTempFileName(string extension = null)
        {
            var root = GetRootDirectory();
            var name = Path.GetRandomFileName();
            return string.IsNullOrEmpty(extension)
                ? Path.Combine(root, name)
                : Path.Combine(root, Path.ChangeExtension(name, extension));
        }

        public string CreateTempSubdirectory(string prefix = null)
        {
            var path = Path.Combine(GetRootDirectory(), $"{prefix}{Path.GetRandomFileName()}");
            Directory.CreateDirectory(path);
            return path;
        }

        public void Dispose()
        {
            if (Directory.Exists(_rootPath))
            {
                Directory.Delete(_rootPath, recursive: true);
            }
        }
    }
}
