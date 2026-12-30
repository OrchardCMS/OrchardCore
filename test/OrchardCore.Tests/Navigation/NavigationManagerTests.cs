using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrchardCore.Navigation;
using OrchardCore.Security.Permissions;

namespace OrchardCore.Tests.Navigation;

public sealed class NavigationManagerTests
{
    private static readonly Permission s_manageTemplates = new("ManageTemplates");
    private static readonly Permission s_manageLiquidTemplates = new("ManageLiquidTemplates");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BuildMenuAsync_EqualPriorityBothPositioned_PreservesLinkedItemRegardlessOfOrder(bool linkedFirst)
    {
        var linkedProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), "am-Templates", item => item
                .Id("templates")
                .Url("/admin/templates")
                .Permission(s_manageTemplates)
                .AddClass("templates-class")));

        var groupingProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), "am-Templates", item => item
                .Add(new LocalizedString("Email", "Email"), "am-Email", child => child
                    .Url("/admin/email"))));

        INavigationProvider[] providers = linkedFirst
            ? [linkedProvider, groupingProvider]
            : [groupingProvider, linkedProvider];

        var manager = CreateManager(providers);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var templates = Assert.Single(items);
        Assert.Equal("/admin/templates", templates.Href);
        Assert.Equal("templates", templates.Id);
        Assert.Equal("am-Templates", templates.Position);
        Assert.Contains(s_manageTemplates, templates.Permissions);
        Assert.Contains("templates-class", templates.Classes);
        var email = Assert.Single(templates.Items);
        Assert.Equal("Email", email.Text.Name);
        Assert.Equal("/admin/email", email.Href);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#")]
    public async Task BuildMenuAsync_EqualPriorityRouteValuesVsPlaceholder_PreservesRouteValuesAndPermissions(string placeholderUrl)
    {
        var placeholderProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), "am-Templates", item => item
                .Url(placeholderUrl)
                .Add(new LocalizedString("Email", "Email"), "am-Email", child => child
                    .Url("/admin/email"))));

        var routeProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), "am-Templates", item => item
                .Action("Index", "Template", "OrchardCore.Templates")
                .Permission(s_manageTemplates)
                .Permission(s_manageLiquidTemplates)));

        var urlHelper = new Mock<IUrlHelper>();
        urlHelper
            .Setup(helper => helper.RouteUrl(It.IsAny<UrlRouteContext>()))
            .Returns((UrlRouteContext ctx) =>
            {
                var values = new RouteValueDictionary(ctx.Values);
                return $"/{values["area"]}/{values["controller"]}/{values["action"]}";
            });

        var urlHelperFactory = new Mock<IUrlHelperFactory>();
        urlHelperFactory
            .Setup(factory => factory.GetUrlHelper(It.IsAny<ActionContext>()))
            .Returns(urlHelper.Object);

        var manager = CreateManager([placeholderProvider, routeProvider], urlHelperFactory.Object);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var templates = Assert.Single(items);
        Assert.Equal("/OrchardCore.Templates/Template/Index", templates.Href);
        Assert.Equal("am-Templates", templates.Position);
        Assert.Equal(2, templates.Permissions.Count);
        Assert.Contains(s_manageTemplates, templates.Permissions);
        Assert.Contains(s_manageLiquidTemplates, templates.Permissions);
        Assert.Single(templates.Items);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BuildMenuAsync_EqualPriorityLinkedWithoutPositionAndUnlinkedWithPosition_PreservesLinkAndAdoptsPosition(bool linkedFirst)
    {
        var linkedProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), item => item
                .Url("/admin/templates")
                .Permission(s_manageTemplates)));

        var groupingProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), "2", item => item
                .Add(new LocalizedString("Email", "Email"), "1", child => child
                    .Url("/admin/email"))));

        INavigationProvider[] providers = linkedFirst
            ? [linkedProvider, groupingProvider]
            : [groupingProvider, linkedProvider];

        var manager = CreateManager(providers);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var templates = Assert.Single(items);
        Assert.Equal("/admin/templates", templates.Href);
        Assert.Equal("2", templates.Position);
        Assert.Contains(s_manageTemplates, templates.Permissions);
        Assert.Single(templates.Items);
    }

    [Fact]
    public async Task BuildMenuAsync_EqualPriorityBothWithoutLink_UsesItemWithPosition()
    {
        var unpositioned = CreateProvider(builder => builder
            .Add(new LocalizedString("Group", "Group"), item => item
                .Id("unpositioned")
                .Add(new LocalizedString("ChildA", "ChildA"), child => child.Url("/a"))));

        var positioned = CreateProvider(builder => builder
            .Add(new LocalizedString("Group", "Group"), "5", item => item
                .Id("positioned")
                .Add(new LocalizedString("ChildB", "ChildB"), child => child.Url("/b"))));

        var manager = CreateManager([unpositioned, positioned]);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var group = Assert.Single(items);
        Assert.Equal("positioned", group.Id);
        Assert.Equal("5", group.Position);
        Assert.Equal(2, group.Items.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BuildMenuAsync_EqualPriorityBothWithLink_PreservesLegacyPrecedence(bool positionedFirst)
    {
        var unpositioned = CreateProvider(builder => builder
            .Add(new LocalizedString("Link", "Link"), item => item
                .Id("unpositioned")
                .Url("/unpositioned")));

        var positioned = CreateProvider(builder => builder
            .Add(new LocalizedString("Link", "Link"), "3", item => item
                .Id("positioned")
                .Url("/positioned")));

        var secondPositioned = CreateProvider(builder => builder
            .Add(new LocalizedString("Link", "Link"), "9", item => item
                .Id("second")
                .Url("/second")));

        INavigationProvider[] providers = positionedFirst
            ? [positioned, secondPositioned]
            : [unpositioned, positioned];

        var manager = CreateManager(providers);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var link = Assert.Single(items);
        Assert.Equal("positioned", link.Id);
        Assert.Equal("/positioned", link.Href);
        Assert.Equal("3", link.Position);
    }

    [Fact]
    public async Task BuildMenuAsync_HigherPriorityPlaceholder_OverridesLowerPriorityLink()
    {
        var linkedProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), "am-Templates", item => item
                .Id("default")
                .Url("/admin/templates")
                .Permission(s_manageTemplates)));

        var overrideProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Templates", "Templates"), "1", item => item
                .Id("override")
                .Add(new LocalizedString("Email", "Email"), "1", child => child
                    .Url("/admin/email")), priority: 1));

        var manager = CreateManager([linkedProvider, overrideProvider]);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var templates = Assert.Single(items);
        Assert.Equal("override", templates.Id);
        Assert.Equal("#", templates.Href);
        Assert.Equal("1", templates.Position);
        Assert.Equal(1, templates.Priority);
        Assert.Empty(templates.Permissions);
        Assert.Single(templates.Items);
    }

    [Fact]
    public async Task BuildMenuAsync_ThreeItemsAscendingPriorities_HighestPriorityWins()
    {
        var p0 = CreateProvider(builder => builder
            .Add(new LocalizedString("Item", "Item"), "0", item => item
                .Id("p0")
                .Url("/p0"), priority: 0));

        var p1 = CreateProvider(builder => builder
            .Add(new LocalizedString("Item", "Item"), "1", item => item
                .Id("p1")
                .Url("/p1"), priority: 1));

        var p2 = CreateProvider(builder => builder
            .Add(new LocalizedString("Item", "Item"), "2", item => item
                .Id("p2")
                .Url("/p2"), priority: 2));

        var manager = CreateManager([p0, p1, p2]);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var item = Assert.Single(items);
        Assert.Equal("p2", item.Id);
        Assert.Equal("/p2", item.Href);
        Assert.Equal("2", item.Position);
        Assert.Equal(2, item.Priority);
    }

    [Fact]
    public async Task BuildMenuAsync_NestedItemsWithSameCaption_MergesRecursivelyPreservingLink()
    {
        var customModule = CreateProvider(builder => builder
            .Add(new LocalizedString("Design", "Design"), design => design
                .Add(new LocalizedString("Templates", "Templates"), "am-Templates", templates => templates
                    .Add(new LocalizedString("Email", "Email"), "am-Email", email => email
                        .Url("/admin/email")))));

        var templatesModule = CreateProvider(builder => builder
            .Add(new LocalizedString("Design", "Design"), design => design
                .Add(new LocalizedString("Templates", "Templates"), "am-Templates", templates => templates
                    .Url("/admin/templates")
                    .Permission(s_manageTemplates))));

        var themesModule = CreateProvider(builder => builder
            .Add(new LocalizedString("Design", "Design"), NavigationConstants.AdminMenuDesignPosition, design => design
                .Id("design")
                .Add(new LocalizedString("Themes", "Themes"), "am-Themes", themes => themes
                    .Url("/admin/themes")), priority: 1));

        var manager = CreateManager([customModule, templatesModule, themesModule]);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var design = Assert.Single(items);
        Assert.Equal("design", design.Id);
        Assert.Equal(NavigationConstants.AdminMenuDesignPosition, design.Position);

        var templates = Assert.Single(design.Items, item => item.Text.Name == "Templates");
        Assert.Equal("/admin/templates", templates.Href);
        Assert.Equal("am-Templates", templates.Position);
        Assert.Contains(s_manageTemplates, templates.Permissions);

        var email = Assert.Single(templates.Items);
        Assert.Equal("Email", email.Text.Name);
        Assert.Equal("/admin/email", email.Href);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BuildMenuAsync_EqualPriorityLinkReplacesGroup_PreservesGroupIdAndUnionsClasses(bool linkedFirst)
    {
        var groupingProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Search", "Search"), "2", item => item
                .Id("search")
                .AddClass("search")
                .Add(new LocalizedString("Index", "Index"), "1", child => child
                    .Url("/admin/search"))));

        var linkedProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("Search", "Search"), item => item
                .Id("custom-node")
                .MenuName("Custom")
                .AddClass("icon-class-fas")
                .Url("/admin/my-page")
                .Permission(s_manageTemplates)));

        INavigationProvider[] providers = linkedFirst
            ? [linkedProvider, groupingProvider]
            : [groupingProvider, linkedProvider];

        var manager = CreateManager(providers);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var search = Assert.Single(items);
        Assert.Equal("search", search.Id);
        Assert.Equal("/admin/my-page", search.Href);
        Assert.Equal("2", search.Position);
        Assert.Contains("search", search.Classes);
        Assert.Contains("icon-class-fas", search.Classes);
        Assert.Contains(s_manageTemplates, search.Permissions);
        Assert.Single(search.Items);
    }

    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(0, 2, 1)]
    [InlineData(1, 0, 2)]
    [InlineData(1, 2, 0)]
    [InlineData(2, 0, 1)]
    [InlineData(2, 1, 0)]
    public async Task BuildMenuAsync_ThreeEqualPriorityItems_PreservesExplicitlyPositionedLinkInAllOrders(int first, int second, int third)
    {
        INavigationProvider[] all =
        [
            CreateProvider(builder => builder
                .Add(new LocalizedString("Templates", "Templates"), "2", item => item
                    .Id("group-id")
                    .AddClass("group-class")
                    .Add(new LocalizedString("Email", "Email"), "1", child => child
                        .Url("/admin/email")))),
            CreateProvider(builder => builder
                .Add(new LocalizedString("Templates", "Templates"), "5", item => item
                    .Id("link-5-id")
                    .AddClass("link-5-class")
                    .Url("/admin/link-5"))),
            CreateProvider(builder => builder
                .Add(new LocalizedString("Templates", "Templates"), item => item
                    .Id("link-unpos-id")
                    .AddClass("link-unpos-class")
                    .Url("/admin/link-unpos"))),
        ];

        var manager = CreateManager([all[first], all[second], all[third]]);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var templates = Assert.Single(items);
        Assert.Equal("/admin/link-5", templates.Href);
        Assert.Equal("5", templates.Position);
        Assert.Equal("link-5-id", templates.Id);
        Assert.Contains("group-class", templates.Classes);
        Assert.Contains("link-5-class", templates.Classes);
        Assert.Single(templates.Items);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BuildMenuAsync_PlaceholderWithGeneratedIdOverLinkedItem_PreservesLinkedItemIdAndUnionsClasses(bool placeholderFirst)
    {
        var linkedProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("General", "General"), "1", item => item
                .Id("general")
                .AddClass("general-class")
                .Url("/admin/settings/general")));

        var placeholderProvider = CreateProvider(builder => builder
            .Add(new LocalizedString("General", "General"), item => item
                .Id("generated-placeholder-id")
                .MenuName("Custom")
                .AddClass("placeholder-class")
                .Add(new LocalizedString("Custom Child", "Custom Child"), "1", child => child
                    .Url("/admin/custom-child"))));

        INavigationProvider[] providers = placeholderFirst
            ? [placeholderProvider, linkedProvider]
            : [linkedProvider, placeholderProvider];

        var manager = CreateManager(providers);

        var items = (await manager.BuildMenuAsync(NavigationConstants.AdminId, CreateActionContext())).ToList();

        var general = Assert.Single(items);
        Assert.Equal("general", general.Id);
        Assert.Equal("/admin/settings/general", general.Href);
        Assert.Equal("1", general.Position);
        Assert.Contains("general-class", general.Classes);
        Assert.Contains("placeholder-class", general.Classes);
        var child = Assert.Single(general.Items);
        Assert.Equal("/admin/custom-child", child.Href);
    }

    private static INavigationProvider CreateProvider(Action<NavigationBuilder> build)
    {
        var provider = new Mock<INavigationProvider>();
        provider
            .Setup(p => p.BuildNavigationAsync(NavigationConstants.AdminId, It.IsAny<NavigationBuilder>()))
            .Callback<string, NavigationBuilder>((_, builder) => build(builder))
            .Returns(ValueTask.CompletedTask);
        return provider.Object;
    }

    private static NavigationManager CreateManager(
        IEnumerable<INavigationProvider> providers,
        IUrlHelperFactory urlHelperFactory = null)
    {
        var authorization = new Mock<IAuthorizationService>();
        authorization
            .Setup(service => service.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object>(),
                It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        return new NavigationManager(
            providers,
            NullLogger<NavigationManager>.Instance,
            urlHelperFactory ?? Mock.Of<IUrlHelperFactory>(),
            authorization.Object);
    }

    private static ActionContext CreateActionContext()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user")], "Test")),
        };

        return new ActionContext
        {
            HttpContext = httpContext,
        };
    }
}
