using OrchardCore.AdminMenu.AdminNodes;
using OrchardCore.AdminMenu.Models;
using OrchardCore.Contents.AdminNodes;
using OrchardCore.Contents.Services;
using OrchardCore.Lists.AdminNodes;
using OrchardCore.Lists.Services;
using OrchardCore.Localization.Data;
using OrchardCore.Navigation;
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
    public async Task GetDescriptorsAsync_NestedContentTypesNode_ListsItsContentTypes()
    {
        // Arrange
        var node = new ContentTypesAdminNode
        {
            ContentTypes =
            [
                new ContentTypeEntry { ContentTypeName = "Article", ContentTypeDisplayName = "Article" },
                new ContentTypeEntry { ContentTypeName = "BlogPost", ContentTypeDisplayName = "Blog Post" },
            ],
        };

        var accessor = CreateAccessor(Placeholder("Content", node));

        // Act
        var descriptors = await new ContentTypesAdminNodeDataLocalizationProvider(accessor).GetDescriptorsAsync();

        // Assert
        AssertDescriptors(descriptors, "Article", "Blog Post");
    }

    [Fact]
    public async Task GetDescriptorsAsync_NestedListsNode_IsListed()
    {
        // Arrange
        var accessor = CreateAccessor(Placeholder("Content", new ListsAdminNode { ContentType = "Blog" }));

        // Act
        var descriptors = await new ListsAdminNodeDataLocalizationProvider(accessor).GetDescriptorsAsync();

        // Assert
        AssertDescriptors(descriptors, "Blog");
    }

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

    private static LinkAdminNode Link(string text, params MenuItem[] items)
        => new() { LinkText = text, Items = [.. items] };

    private static PlaceholderAdminNode Placeholder(string text, params MenuItem[] items)
        => new() { LinkText = text, Items = [.. items] };
}
