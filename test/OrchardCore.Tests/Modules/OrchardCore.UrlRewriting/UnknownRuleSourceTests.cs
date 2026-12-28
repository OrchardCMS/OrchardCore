using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Localization;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization;
using OrchardCore.Recipes.Models;
using OrchardCore.UrlRewriting;
using OrchardCore.UrlRewriting.Controllers;
using OrchardCore.UrlRewriting.Models;
using OrchardCore.UrlRewriting.Recipes;

namespace OrchardCore.Tests.Modules.OrchardCore.UrlRewriting;

public class UnknownRuleSourceTests
{
    private const string ExpectedMessage = "Unable to find a rule-source that can handle the source 'Unknown'.";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Create_UnknownSource_NotifiesAndRedirectsToTheList(bool isPost)
    {
        // Arrange
        LocalizedHtmlString message = null;
        var notifier = new Mock<INotifier>();
        notifier
            .Setup(x => x.AddAsync(NotifyType.Error, It.IsAny<LocalizedHtmlString>()))
            .Callback<NotifyType, LocalizedHtmlString>((_, value) => message = value)
            .Returns(ValueTask.CompletedTask);

        var controller = CreateController(notifier.Object);

        // Act
        var result = isPost ? await controller.CreatePOST("Unknown") : await controller.Create("Unknown");

        // Assert
        Assert.Equal(nameof(AdminController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
        Assert.NotNull(message);

        // The arguments of the message are formatted when it is written to the page.
        using var writer = new StringWriter();
        message.WriteTo(writer, HtmlEncoder.Default);
        Assert.Equal(ExpectedMessage, writer.ToString());
    }

    [Fact]
    public async Task ExecuteAsync_UnknownSource_ReportsTheSource()
    {
        // Arrange
        var step = new UrlRewritingStep(
            Mock.Of<IRewriteRulesManager>(),
            new StringLocalizer<UrlRewritingStep>(new NullStringLocalizerFactory()));

        var context = new RecipeExecutionContext
        {
            Name = "UrlRewriting",
            Step = new JsonObject
            {
                ["name"] = "UrlRewriting",
                ["Rules"] = new JsonArray(new JsonObject { ["Source"] = "Unknown" }),
            },
        };

        // Act
        await step.ExecuteAsync(context);

        // Assert
        Assert.Equal(ExpectedMessage, Assert.Single(context.Errors));
    }

    private static AdminController CreateController(INotifier notifier)
    {
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(x => x.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        // No rule source is registered.
        var services = new ServiceCollection()
            .AddOptions()
            .AddSingleton(authorizationService.Object)
            .AddSingleton(notifier)
            .AddSingleton(Mock.Of<IDisplayManager<RewriteRule>>())
            .AddSingleton(Mock.Of<IShellReleaseManager>())
            .AddSingleton(Mock.Of<IRewriteRulesManager>())
            .AddSingleton(Mock.Of<IUpdateModelAccessor>())
            .AddSingleton<IStringLocalizerFactory, NullStringLocalizerFactory>()
            .AddSingleton<IHtmlLocalizerFactory, HtmlLocalizerFactory>()
            .AddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>))
            .AddTransient(typeof(IHtmlLocalizer<>), typeof(HtmlLocalizer<>))
            .BuildServiceProvider();

        var controller = ActivatorUtilities.CreateInstance<AdminController>(services);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext(),
        };

        return controller;
    }
}
