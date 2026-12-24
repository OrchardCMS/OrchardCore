using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrchardCore.Deployment.Controllers;
using OrchardCore.Deployment.Jobs;
using OrchardCore.Deployment.Services;
using OrchardCore.Deployment.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.FileStorage;
using OrchardCore.Infrastructure;
using OrchardCore.Jobs;
using OrchardCore.Jobs.Models;
using OrchardCore.Recipes.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Deployment;

public sealed class ImportControllerTests : IDisposable
{
    private readonly Mock<IDeploymentManager> _deploymentManager = new();
    private readonly Mock<IAuthorizationService> _authorization = new();
    private readonly Mock<IDisplayManager<ImportPackageViewModel>> _packageDisplayManager = new();
    private readonly Mock<IDisplayManager<ImportJsonViewModel>> _jsonDisplayManager = new();
    private readonly Mock<INotifier> _notifier = new();
    private readonly Mock<IJobManager> _jobManager = new();
    private readonly JobRequest _jobRequest = new();
    private readonly TestTempDirectoryProvider _tempDirectoryProvider = new();
    private readonly ImportController _controller;
    private string _jobFolder;

    public ImportControllerTests()
    {
        _authorization
            .Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        _packageDisplayManager
            .Setup(d => d.BuildEditorAsync(It.IsAny<ImportPackageViewModel>(), It.IsAny<IUpdateModel>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Mock.Of<IShape>());

        _packageDisplayManager
            .Setup(d => d.UpdateEditorAsync(It.IsAny<ImportPackageViewModel>(), It.IsAny<IUpdateModel>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Mock.Of<IShape>());

        _jsonDisplayManager
            .Setup(d => d.BuildEditorAsync(It.IsAny<ImportJsonViewModel>(), It.IsAny<IUpdateModel>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Mock.Of<IShape>());

        _jsonDisplayManager
            .Setup(d => d.UpdateEditorAsync(It.IsAny<ImportJsonViewModel>(), It.IsAny<IUpdateModel>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Mock.Of<IShape>());

        _jobManager
            .Setup(m => m.EnqueueAsync<DeploymentImportJob>(It.IsAny<object>(), It.IsAny<Action<JobRequest>>()))
            .Callback((object parameters, Action<JobRequest> configure) =>
            {
                _jobFolder = ((DeploymentImportJobParameters)parameters).Folder;
                configure(_jobRequest);
            })
            .ReturnsAsync(new JobRun { RunId = "run-1" });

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
    public async Task Json_Get_ReturnsViewWithEditor()
    {
        var result = await _controller.Json();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ImportJsonViewModel>(viewResult.Model);
        Assert.NotNull(model.Editor);
    }

    [Fact]
    public async Task Index_Get_ReturnsViewWithEditor()
    {
        var result = await _controller.Index();

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ImportPackageViewModel>(viewResult.Model);
        Assert.NotNull(model.Editor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{invalid-json")]
    public async Task Json_Post_InvalidJson_ReturnsViewWithModelError(string json)
    {
        var model = new ImportJsonViewModel
        {
            Json = json,
        };

        var result = await _controller.Json(model);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(model, viewResult.Model);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportJsonViewModel.Json), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Json_Post_ValidJson_ImportsRecipeAndRedirects()
    {
        var recipeExistsDuringImport = false;
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .Callback<IFileProvider>(fp => recipeExistsDuringImport = fp.GetFileInfo("Recipe.json").Exists)
            .Returns(Task.CompletedTask);

        var model = new ImportJsonViewModel
        {
            Json = """{"steps":[]}""",
        };

        var result = await _controller.Json(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Json), redirectResult.ActionName);
        Assert.True(recipeExistsDuringImport);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Once);
        _notifier.Verify(n => n.AddAsync(NotifyType.Success, It.IsAny<LocalizedHtmlString>()), Times.Once);
    }

    [Fact]
    public async Task Json_Post_RecipeExecutionException_ReturnsViewWithModelError()
    {
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .ThrowsAsync(new RecipeExecutionException(new RecipeStepResult { StepName = "test", IsSuccessful = false, Errors = ["Step failed"] }));

        var model = new ImportJsonViewModel
        {
            Json = """{"steps":[]}""",
        };

        var result = await _controller.Json(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportJsonViewModel.Json), _controller.ModelState.Keys);
    }

    [Fact]
    public async Task Index_Post_MissingFile_ReturnsViewWithModelError()
    {
        var model = new ImportPackageViewModel
        {
            ImportedPackage = null,
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportPackageViewModel.ImportedPackage), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_UnsupportedExtension_ReturnsViewWithModelError()
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("test"));
        var model = new ImportPackageViewModel
        {
            ImportedPackage = CreateFormFile(stream, "recipe.txt", "text/plain"),
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportPackageViewModel.ImportedPackage), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_ValidJsonFile_ImportsRecipeAndRedirects()
    {
        var recipeExistsDuringImport = false;
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .Callback<IFileProvider>(fp => recipeExistsDuringImport = fp.GetFileInfo("Recipe.json").Exists)
            .Returns(Task.CompletedTask);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""{"steps":[]}"""));
        var model = new ImportPackageViewModel
        {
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
    public async Task Index_Post_InvalidJsonFile_ReturnsViewWithModelError(string json)
    {
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var model = new ImportPackageViewModel
        {
            ImportedPackage = CreateFormFile(stream, "custom.json", "application/json"),
        };

        var result = await _controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportPackageViewModel.ImportedPackage), _controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Index_Post_ValidZipFile_ExtractsAndImportsPackage()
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

        var model = new ImportPackageViewModel
        {
            ImportedPackage = CreateFormFile(zipStream, "package.zip", "application/zip"),
        };

        var result = await _controller.Index(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Index), redirectResult.ActionName);
        Assert.True(recipeExistsDuringImport);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_tempDirectoryProvider.GetRootDirectory()));
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Once);
    }

    [Fact]
    public async Task Index_Post_RejectedByFileCreationService_ReturnsViewWithModelError()
    {
        var handler = new Mock<IFileEventHandler>();
        handler
            .Setup(h => h.CreatingAsync(It.IsAny<FileCreatingContext>(), It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FileCreatingContext _, Stream stream, CancellationToken _) =>
                FileCreatingResult.Failed(stream, new ResultError { Message = new LocalizedString("Rejected", "File rejected.") }));

        var controller = CreateController(new FileCreationService([handler.Object]));

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""{"steps":[]}"""));
        var model = new ImportPackageViewModel
        {
            ImportedPackage = CreateFormFile(stream, "custom.json", "application/json"),
        };

        var result = await controller.Index(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(nameof(ImportPackageViewModel.ImportedPackage), controller.ModelState.Keys);
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    [Fact]
    public async Task Json_Post_UnexpectedException_ReturnsViewWithSummaryError()
    {
        _deploymentManager
            .Setup(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure."));

        var model = new ImportJsonViewModel
        {
            Json = """{"steps":[]}""",
        };

        var result = await _controller.Json(model);

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Contains(string.Empty, _controller.ModelState.Keys);
        Assert.DoesNotContain(nameof(ImportJsonViewModel.Json), _controller.ModelState.Keys);
    }

    [Fact]
    public async Task Index_Post_JobsEnabled_QueuesImportAndKeepsItsFiles()
    {
        var controller = CreateController(jobsEnabled: true);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""{"steps":[]}"""));
        var model = new ImportPackageViewModel
        {
            ImportedPackage = CreateFormFile(stream, "custom.json", "application/json"),
        };

        var result = await controller.Index(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Index), redirectResult.ActionName);
        Assert.Equal("custom.json", _jobRequest.Title);
        AssertImportIsQueued();
    }

    [Fact]
    public async Task Json_Post_JobsEnabled_QueuesImportAndKeepsItsFiles()
    {
        var controller = CreateController(jobsEnabled: true);
        var model = new ImportJsonViewModel
        {
            Json = """{"steps":[]}""",
        };

        var result = await controller.Json(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ImportController.Json), redirectResult.ActionName);
        Assert.Null(_jobRequest.Title);
        AssertImportIsQueued();
    }

    [Fact]
    public async Task Json_Post_QueueingFails_DeletesFilesAndReturnsViewWithSummaryError()
    {
        _jobManager
            .Setup(m => m.EnqueueAsync<DeploymentImportJob>(It.IsAny<object>(), It.IsAny<Action<JobRequest>>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure."));

        var controller = CreateController(jobsEnabled: true);
        var model = new ImportJsonViewModel
        {
            Json = """{"steps":[]}""",
        };

        var result = await controller.Json(model);

        Assert.IsType<ViewResult>(result);
        Assert.Contains(string.Empty, controller.ModelState.Keys);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_tempDirectoryProvider.GetRootDirectory()));
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
    }

    // The run is executed by this server, which holds the files, as the current user, and it deletes the files.
    private void AssertImportIsQueued()
    {
        Assert.True(_jobRequest.RequireCurrentNode);
        Assert.True(_jobRequest.RunAsUser);
        Assert.True(File.Exists(Path.Combine(_jobFolder, "Recipe.json")));
        _deploymentManager.Verify(d => d.ImportDeploymentPackageAsync(It.IsAny<IFileProvider>()), Times.Never);
        _notifier.Verify(n => n.AddAsync(NotifyType.Success, It.Is<LocalizedHtmlString>(message => message.Value.Contains("/runs/run-1"))), Times.Once);
    }

    private static FormFile CreateFormFile(MemoryStream stream, string fileName, string contentType)
        => new(stream, 0, stream.Length, nameof(ImportPackageViewModel.ImportedPackage), fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType,
        };

    private ImportController CreateController(FileCreationService fileCreationService = null, bool jobsEnabled = false)
    {
        var stringLocalizer = new Mock<IStringLocalizer<ImportController>>();
        stringLocalizer.Setup(s => s[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        stringLocalizer.Setup(s => s[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] args) => new LocalizedString(key, string.Format(key, args)));

        var htmlLocalizer = new Mock<IHtmlLocalizer<ImportController>>();
        htmlLocalizer.Setup(h => h[It.IsAny<string>()]).Returns((string key) => new LocalizedHtmlString(key, key));
        htmlLocalizer.Setup(h => h[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] args) => new LocalizedHtmlString(key, string.Format(key, args)));

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(u => u.Action(It.IsAny<UrlActionContext>())).Returns((UrlActionContext context) => $"/runs/{new RouteValueDictionary(context.Values)["runId"]}");

        var jobOptions = new JobOptions();
        if (jobsEnabled)
        {
            jobOptions.AddJob<DeploymentImportJob>(DeploymentImportJob.Name);
        }

        return new ImportController(
            _deploymentManager.Object,
            _authorization.Object,
            fileCreationService ?? new FileCreationService([]),
            _tempDirectoryProvider,
            _packageDisplayManager.Object,
            _jsonDisplayManager.Object,
            Mock.Of<IUpdateModelAccessor>(),
            _notifier.Object,
            NullLogger<ImportController>.Instance,
            jobManagers: jobsEnabled ? [_jobManager.Object] : [],
            Options.Create(jobOptions),
            htmlLocalizer.Object,
            stringLocalizer.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            Url = urlHelper.Object,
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
