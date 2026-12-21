using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.Contents;
using OrchardCore.Dashboards.Controllers;
using OrchardCore.Dashboards.Services;
using OrchardCore.Dashboards.ViewModels;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Security;
using static OrchardCore.Tests.Modules.OrchardCore.Dashboards.DashboardTestHelper;

namespace OrchardCore.Tests.Modules.OrchardCore.Dashboards;

public class DashboardControllerTests
{
    [Fact]
    public async Task Index_UserDashboard_ShowsOnlyWidgetsUserCanView()
    {
        var model = await GetIndexModelAsync(UserType, canManage: true);

        Assert.True(model.CanManageDashboard);
        Assert.Equal(["widget1"], model.Dashboards.Select(wrapper => wrapper.Dashboard.ContentItemId));
    }

    [Fact]
    public async Task Index_SiteDashboardViewer_ShowsOnlyWidgetsUserCanView()
    {
        var model = await GetIndexModelAsync(SiteType, canManage: false);

        Assert.False(model.CanManageDashboard);
        Assert.Equal(["widget1"], model.Dashboards.Select(wrapper => wrapper.Dashboard.ContentItemId));
    }

    [Fact]
    public async Task Index_SiteDashboardManager_ShowsEveryWidget()
    {
        var model = await GetIndexModelAsync(SiteType, canManage: true);

        Assert.Equal(["widget1", "widget2"], model.Dashboards.Select(wrapper => wrapper.Dashboard.ContentItemId));
    }

    // Renders a dashboard of two widgets, for a user with the permission to view the first one only.
    private static async Task<DashboardViewModel> GetIndexModelAsync(string typeName, bool canManage)
    {
        var type = CreateOptions().Types[typeName];
        var user = CreateUser("user1");

        var dashboardManager = new Mock<IDashboardManager>();
        dashboardManager.Setup(manager => manager.GetType(typeName)).Returns(type);
        dashboardManager.Setup(manager => manager.CanManageAsync(user, type)).ReturnsAsync(canManage);
        dashboardManager.Setup(manager => manager.CanViewAsync(user, type)).ReturnsAsync(true);
        dashboardManager.Setup(manager => manager.GetWidgetsAsync(user, type, false))
            .ReturnsAsync([CreateWidget(typeName, "user1", id: 1), CreateWidget(typeName, "user1", id: 2)]);

        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(service => service.AuthorizeAsync(user, It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync((ClaimsPrincipal _, object resource, IEnumerable<IAuthorizationRequirement> requirements) =>
                resource is ContentItem { ContentItemId: "widget1" } &&
                requirements.All(requirement => requirement is PermissionRequirement permissionRequirement &&
                    permissionRequirement.Permission.Name == CommonPermissions.ViewContent.Name)
                    ? AuthorizationResult.Success()
                    : AuthorizationResult.Failed());

        var controller = new DashboardController(
            authorizationService.Object,
            dashboardManager.Object,
            Mock.Of<IContentManager>(),
            Mock.Of<IContentItemDisplayManager>(),
            CreateContentDefinitionManager(),
            Mock.Of<IUpdateModelAccessor>(),
            Mock.Of<IStringLocalizerFactory>(),
            Mock.Of<YesSql.ISession>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user },
            },
        };

        var result = Assert.IsType<ViewResult>(await controller.Index(typeName));

        return Assert.IsType<DashboardViewModel>(result.Model);
    }
}
