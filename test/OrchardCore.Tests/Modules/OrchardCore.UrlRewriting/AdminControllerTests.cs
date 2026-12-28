using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization;
using OrchardCore.UrlRewriting;
using OrchardCore.UrlRewriting.Controllers;
using OrchardCore.UrlRewriting.Models;
using OrchardCore.UrlRewriting.Services;
using OrchardCore.UrlRewriting.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.UrlRewriting;

public class AdminControllerTests
{
    [Fact]
    public async Task Create_SourceWithoutDescription_ShowsItsTechnicalName()
    {
        // Arrange. The source is resolvable, but it isn't registered with 'AddRewriteRuleSource'.
        var services = new ServiceCollection()
            .AddOptions()
            .AddKeyedSingleton(typeof(IUrlRewriteRuleSource), "Custom", new UrlRedirectRuleSource())
            .BuildServiceProvider();

        // Act
        var result = await CreateController(services).Create("Custom");

        // Assert
        var model = Assert.IsType<RewriteRuleViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Custom", model.DisplayName);
    }

    [Fact]
    public async Task Create_DescribedSource_ShowsItsDisplayName()
    {
        // Arrange
        var services = new ServiceCollection()
            .AddOptions()
            .AddRewriteRuleSource<UrlRedirectRuleSource>("Custom")
            .BuildServiceProvider();

        // Act
        var result = await CreateController(services).Create("Custom");

        // Assert
        var model = Assert.IsType<RewriteRuleViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal("Redirect", model.DisplayName);
    }

    private static AdminController CreateController(IServiceProvider services)
    {
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(x => x.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        var rulesManager = new Mock<IRewriteRulesManager>();
        rulesManager
            .Setup(x => x.NewAsync("Custom", null))
            .ReturnsAsync(new RewriteRule { Source = "Custom" });

        return new AdminController(
            Mock.Of<IDisplayManager<RewriteRule>>(),
            authorizationService.Object,
            Mock.Of<INotifier>(),
            Mock.Of<IShellReleaseManager>(),
            rulesManager.Object,
            Mock.Of<IUpdateModelAccessor>(),
            services,
            services.GetRequiredService<IOptions<UrlRewriteRuleSourceOptions>>(),
            Mock.Of<IStringLocalizer<AdminController>>(),
            Mock.Of<IHtmlLocalizer<AdminController>>(),
            new NullStringLocalizerFactory())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext(),
            },
        };
    }
}
