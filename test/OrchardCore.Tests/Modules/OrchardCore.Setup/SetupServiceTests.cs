using OrchardCore.Abstractions.Setup;
using OrchardCore.Data;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Builders;
using OrchardCore.Setup.Services;

namespace OrchardCore.Modules.OrchardCore.Setup.Tests;

public class SetupServiceTests
{
    [Fact]
    public async Task SetupAsync_RecipeNotFound_FailsBeforeCreatingTheDatabase()
    {
        // Arrange
        var shellContextFactory = new Mock<IShellContextFactory>();
        var dbConnectionValidator = new Mock<IDbConnectionValidator>();

        var setupService = new SetupService(
            Mock.Of<IShellHost>(),
            Mock.Of<IHostEnvironment>(),
            shellContextFactory.Object,
            Mock.Of<ISetupUserIdGenerator>(),
            [],
            Mock.Of<ILogger<SetupService>>(),
            Mock.Of<IStringLocalizer<SetupService>>(),
            Mock.Of<IHostApplicationLifetime>(),
            Mock.Of<IHttpContextAccessor>(),
            dbConnectionValidator.Object);

        var context = new SetupContext
        {
            ShellSettings = new ShellSettings { Name = "Tenant1" }.AsUninitialized(),
            Errors = new Dictionary<string, string>(),
            Recipe = null,
        };

        // Act
        await setupService.SetupAsync(context);

        // Assert
        Assert.Single(context.Errors);
        Assert.True(context.ShellSettings.IsUninitialized());
        shellContextFactory.VerifyNoOtherCalls();
        dbConnectionValidator.VerifyNoOtherCalls();
    }
}
