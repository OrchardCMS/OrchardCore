using OrchardCore.AdminMenu.AdminNodes;
using OrchardCore.AdminMenu.Models;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Contents.AdminNodes;
using OrchardCore.Contents.Services;
using OrchardCore.Lists.AdminNodes;
using OrchardCore.Lists.Services;
using OrchardCore.Localization.Data;
using OrchardCore.Navigation;
using OrchardCore.Tests.Apis.Context;
using AdminMenuModel = OrchardCore.AdminMenu.Models.AdminMenu;

namespace OrchardCore.AdminMenu.Services.Tests;

public sealed class AdminNodeDataLocalizationProviderTests
{
    [Fact]
    public async Task GetDescriptorsAsync_NestedLinkNodes_AreListed()
    {
        // Arrange
        var accessor = CreateAccessor(
            Link("Blog"),
            Placeholder("Content",
                Link("Content Items",
                    Link("Drafts"))));

        // Act
        var descriptors = await new LinkAdminNodeDataLocalizationProvider(accessor).GetDescriptorsAsync();

        // Assert
        AssertDescriptors(descriptors, "Blog", "Content Items", "Drafts");
    }

    [Fact]
    public async Task GetDescriptorsAsync_NestedPlaceholderNodes_AreListed()
    {
        // Arrange
        var accessor = CreateAccessor(
            Placeholder("Content",
                Placeholder("Pages")),
            Link("Blog",
                Placeholder("Archives")));

        // Act
        var descriptors = await new PlaceholderAdminNodeDataLocalizationProvider(accessor).GetDescriptorsAsync();

        // Assert
        AssertDescriptors(descriptors, "Content", "Pages", "Archives");
    }

    [Fact]
    public async Task GetDescriptorsAsync_NestedContentTypesNode_ListsTheCurrentNamesOfItsContentTypes()
    {
        // Arrange
        var node = new ContentTypesAdminNode
        {
            ContentTypes =
            [
                new ContentTypeEntry { ContentTypeName = "Article", ContentTypeDisplayName = "Article" },
                new ContentTypeEntry { ContentTypeName = "BlogPost", ContentTypeDisplayName = "Name before a rename" },
                new ContentTypeEntry { ContentTypeName = "Deleted", ContentTypeDisplayName = "Deleted" },
            ],
        };

        var accessor = CreateAccessor(Placeholder("Content", node));

        // Act
        var descriptors = await new ContentTypesAdminNodeDataLocalizationProvider(accessor, CreateContentDefinitionManager()).GetDescriptorsAsync();

        // Assert
        AssertDescriptors(descriptors, "Article", "Blog Post");
    }

    [Fact]
    public async Task GetDescriptorsAsync_ContentTypesNodeShowingAll_ListsEveryContentType()
    {
        // Arrange
        var accessor = CreateAccessor(new ContentTypesAdminNode { ShowAll = true });

        // Act
        var descriptors = await new ContentTypesAdminNodeDataLocalizationProvider(accessor, CreateContentDefinitionManager()).GetDescriptorsAsync();

        // Assert
        AssertDescriptors(descriptors, "Article", "Blog", "Blog Post");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetDescriptorsAsync_ContentTypesNode_ListsTheTextsOfItsMenuItems(bool showAll)
    {
        // Arrange
        var node = new ContentTypesAdminNode
        {
            MenuName = "Main",
            ShowAll = showAll,
            ContentTypes = [new ContentTypeEntry { ContentTypeName = "BlogPost", ContentTypeDisplayName = "Name before a rename" }],
        };

        var contentDefinitionManager = CreateContentDefinitionManager();
        var authorizationService = new Mock<IAuthorizationService>();
        authorizationService
            .Setup(a => a.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<object>(), It.IsAny<IEnumerable<IAuthorizationRequirement>>()))
            .ReturnsAsync(AuthorizationResult.Success());

        var navigationBuilder = new ContentTypesAdminNodeNavigationBuilder(
            contentDefinitionManager,
            Mock.Of<LinkGenerator>(),
            new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
            authorizationService.Object,
            NullLogger<ContentTypesAdminNodeNavigationBuilder>.Instance);

        // Act
        var descriptors = await new ContentTypesAdminNodeDataLocalizationProvider(CreateAccessor(node), contentDefinitionManager).GetDescriptorsAsync();
        var menuItems = await BuildMenuItemsAsync(navigationBuilder, node);

        // Assert
        Assert.Equal(showAll ? 3 : 1, menuItems.Count);
        AssertTranslatable(menuItems, descriptors);
    }

    [Fact]
    public async Task GetDescriptorsAsync_NestedListsNode_ListsTheNameOfItsContentType()
    {
        // Arrange
        var accessor = CreateAccessor(Placeholder("Content", new ListsAdminNode { ContentType = "BlogPost" }));

        // Act
        var descriptors = await new ListsAdminNodeDataLocalizationProvider(accessor, CreateContentDefinitionManager()).GetDescriptorsAsync();

        // Assert
        AssertDescriptors(descriptors, "Blog Post");
    }

    [Theory]
    [InlineData("Blog", false)]
    [InlineData("Deleted", true)]
    [InlineData(null, true)]
    public async Task GetDescriptorsAsync_ListsNodeWithoutParentItem_ListsNothing(string contentType, bool addContentTypeAsParent)
    {
        // Arrange
        var accessor = CreateAccessor(new ListsAdminNode { ContentType = contentType, AddContentTypeAsParent = addContentTypeAsParent });

        // Act
        var descriptors = await new ListsAdminNodeDataLocalizationProvider(accessor, CreateContentDefinitionManager()).GetDescriptorsAsync();

        // Assert
        Assert.Empty(descriptors);
    }

    [Fact]
    public async Task GetDescriptorsAsync_ListsNode_ListsTheTextOfItsParentItem()
    {
        // Arrange
        var node = new ListsAdminNode { MenuName = "Main", ContentType = "BlogPost" };
        var contentDefinitionManager = CreateContentDefinitionManager();

        // The query of the content items returns none, as only the parent item is checked.
        var session = new Mock<YesSql.ISession> { DefaultValue = DefaultValue.Mock };
        var navigationBuilder = new ListsAdminNodeNavigationBuilder(
            contentDefinitionManager,
            Mock.Of<IContentManager>(),
            session.Object,
            NullLogger<ListsAdminNodeNavigationBuilder>.Instance);

        // Act
        var descriptors = await new ListsAdminNodeDataLocalizationProvider(CreateAccessor(node), contentDefinitionManager).GetDescriptorsAsync();
        var menuItems = await BuildMenuItemsAsync(navigationBuilder, node);

        // Assert
        Assert.Single(menuItems);
        AssertTranslatable(menuItems, descriptors);
    }

    [Fact]
    public async Task BuildNavigationAsync_ListsNode_OnlyItsParentItemHasTheContextOfTheMenu()
    {
        // Arrange
        // The Blog recipe creates a content item with the same text as the name of its content type, "Blog".
        using var context = new SiteContext { RecipeName = "Blog" };
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var node = new ListsAdminNode { MenuName = "Main", ContentType = "Blog" };
            var navigationBuilder = scope.ServiceProvider.GetServices<IAdminNodeNavigationBuilder>()
                .Single(builder => builder.Name == nameof(ListsAdminNode));

            // Act
            var menuItems = await BuildMenuItemsAsync(navigationBuilder, node);

            // Assert
            var parent = Assert.Single(menuItems);
            Assert.Equal("Blog", parent.Text.Name);
            Assert.Equal("Main", parent.MenuName);

            var contentItem = Assert.Single(parent.Items);
            Assert.Equal("Blog", contentItem.Text.Name);
            Assert.Null(contentItem.MenuName);
        });
    }

    private static async Task<List<MenuItem>> BuildMenuItemsAsync(IAdminNodeNavigationBuilder navigationBuilder, AdminNode node)
    {
        var builder = new NavigationBuilder();
        await navigationBuilder.BuildNavigationAsync(node, builder, [navigationBuilder]);

        return builder.Build();
    }

    /// <summary>
    /// Checks that the listed strings are the ones that the admin themes translate the menu items with.
    /// </summary>
    private static void AssertTranslatable(IEnumerable<MenuItem> menuItems, IEnumerable<DataLocalizedString> descriptors)
        => Assert.Equal(
            menuItems.Select(item => (DataLocalizationContext.AdminMenu(item.MenuName), item.Text.Name)).Order(),
            descriptors.Select(descriptor => (descriptor.Context, descriptor.Name)).Order());

    private static void AssertDescriptors(IEnumerable<DataLocalizedString> descriptors, params string[] names)
    {
        Assert.Equal(names, descriptors.Select(descriptor => descriptor.Name));
        Assert.All(descriptors, descriptor => Assert.Equal("Admin Menus:Main", descriptor.Context));
    }

    private static IAdminMenuAccessor CreateAccessor(params AdminNode[] nodes)
    {
        var accessor = new Mock<IAdminMenuAccessor>();
        accessor
            .Setup(a => a.GetAdminMenusAsync())
            .ReturnsAsync([new AdminMenuModel { Name = "Main", MenuItems = [.. nodes] }]);

        return accessor.Object;
    }

    private static IContentDefinitionManager CreateContentDefinitionManager()
    {
        ContentTypeDefinition[] definitions = [new("Article", "Article"), new("Blog", "Blog"), new("BlogPost", "Blog Post")];

        var manager = new Mock<IContentDefinitionManager>();
        manager
            .Setup(m => m.ListTypeDefinitionsAsync())
            .ReturnsAsync(definitions);
        manager
            .Setup(m => m.GetTypeDefinitionAsync(It.IsAny<string>()))
            .ReturnsAsync((string name) => definitions.FirstOrDefault(definition => definition.Name == name));

        return manager.Object;
    }

    private static LinkAdminNode Link(string text, params MenuItem[] items)
        => new() { LinkText = text, Items = [.. items] };

    private static PlaceholderAdminNode Placeholder(string text, params MenuItem[] items)
        => new() { LinkText = text, Items = [.. items] };
}
