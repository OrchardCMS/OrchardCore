using OrchardCore.AdminMenu.AdminNodes;
using OrchardCore.AdminMenu.Models;
using OrchardCore.Contents.AdminNodes;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Lists.AdminNodes;
using OrchardCore.Navigation;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.AdminMenu.Services.Tests;

public sealed class AdminNodeNavigationBuilderTests
{
    [Fact]
    public async Task BuildNavigation_AdminNodes_SetsUniqueItemIds()
    {
        using var context = new BlogContext();
        await context.InitializeAsync();

        await context.UsingTenantScopeAsync(async scope =>
        {
            var httpContextAccessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
            httpContextAccessor.HttpContext ??= new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            httpContextAccessor.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, OrchardCoreConstants.Roles.Administrator)], "Test"));

            var link = Assert.Single(await BuildAsync(scope, new LinkAdminNode { UniqueId = "link", LinkText = "Link", LinkUrl = "/link" }));
            Assert.Equal("link", link.Id);

            var placeholder = Assert.Single(await BuildAsync(scope, new PlaceholderAdminNode { UniqueId = "placeholder", LinkText = "Placeholder" }));
            Assert.Equal("placeholder", placeholder.Id);

            var contentTypes = await BuildAsync(scope, new ContentTypesAdminNode
            {
                UniqueId = "types",
                ContentTypes = [new() { ContentTypeName = "Article" }, new() { ContentTypeName = "Page" }],
            });
            Assert.Equal(["types_Article", "types_Page"], contentTypes.Select(item => item.Id));

            var list = Assert.Single(await BuildAsync(scope, new ListsAdminNode { UniqueId = "list", ContentType = "Blog", AddContentTypeAsParent = true }));
            Assert.Equal("list", list.Id);
            Assert.Equal($"list_{context.BlogContentItemId}", Assert.Single(list.Items).Id);
        });
    }

    private static async Task<List<MenuItem>> BuildAsync(ShellScope scope, AdminNode node)
    {
        var nodeBuilders = scope.ServiceProvider.GetServices<IAdminNodeNavigationBuilder>();
        var builder = new NavigationBuilder();

        await nodeBuilders.Single(nodeBuilder => nodeBuilder.Name == node.GetType().Name).BuildNavigationAsync(node, builder, nodeBuilders);

        return builder.Build();
    }
}
