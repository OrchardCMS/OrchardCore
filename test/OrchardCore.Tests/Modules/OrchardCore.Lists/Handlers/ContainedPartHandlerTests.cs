using System.Text.Json;
using System.Text.Json.Nodes;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Lists.Handlers;
using OrchardCore.Lists.Models;

namespace OrchardCore.Tests.Modules.OrchardCore.Lists.Handlers;

public class ContainedPartHandlerTests
{
    private readonly Mock<IContentDefinitionManager> _contentDefinitionManager;
    private readonly Mock<IServiceProvider> _serviceProvider;
    private readonly ContainedPartHandler _handler;

    public ContainedPartHandlerTests()
    {
        _contentDefinitionManager = new Mock<IContentDefinitionManager>();
        _serviceProvider = new Mock<IServiceProvider>();
        _serviceProvider
            .Setup(sp => sp.GetService(typeof(IContentDefinitionManager)))
            .Returns(_contentDefinitionManager.Object);

        var localizer = new Mock<IStringLocalizer<ContainedPartHandler>>();
        localizer
            .Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns<string, object[]>((s, args) => new LocalizedString(s, string.Format(s, args)));

        _handler = new ContainedPartHandler(_serviceProvider.Object, localizer.Object);
    }

    [Fact]
    public async Task ValidatingAsync_ContentTypeIsNotContained_NotFail()
    {
        _contentDefinitionManager
            .Setup(m => m.ListTypeDefinitionsAsync())
            .ReturnsAsync([]);

        var contentItem = new ContentItem { ContentType = "Page" };
        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Empty(context.ContentValidateResult.Errors);
    }

    [Fact]
    public async Task ValidatingAsync_ContainedTypeHasNoContainedPart_NotFail()
    {
        SetupBlogWithBlogPostContainedType();

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Empty(context.ContentValidateResult.Errors);
    }

    [Fact]
    public async Task ValidatingAsync_ListContentItemIdIsEmpty_Failss()
    {
        SetupBlogWithBlogPostContainedType();

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        contentItem.Alter<ContainedPart>(p =>
        {
            p.ListContentItemId = string.Empty;
            p.ListContentType = "Blog";
        });

        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Contains(context.ContentValidateResult.Errors,
            e => e.MemberNames.Contains(nameof(ContainedPart.ListContentItemId)));
    }

    [Fact]
    public async Task ValidatingAsync_ListContentTypeIsEmpty_NotFail()
    {
        SetupBlogWithBlogPostContainedType();

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        contentItem.Weld<ContainedPart>();
        contentItem.Alter<ContainedPart>(p =>
        {
            p.ListContentItemId = "some-id";
            p.ListContentType = string.Empty;
        });

        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Empty(context.ContentValidateResult.Errors);
    }

    [Fact]
    public async Task ValidatingAsync_ContainedPartIsValid_NotFail()
    {
        SetupBlogWithBlogPostContainedType();

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        contentItem.Weld<ContainedPart>();
        contentItem.Alter<ContainedPart>(p =>
        {
            p.ListContentItemId = "blog-content-item-id";
            p.ListContentType = "Blog";
        });

        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Empty(context.ContentValidateResult.Errors);
    }

    [Fact]
    public async Task ValidatingAsync_ContentTypeIsNotInContainedTypes_NotFail()
    {
        SetupBlogWithBlogPostContainedType();

        var contentItem = new ContentItem { ContentType = "Article" };
        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Empty(context.ContentValidateResult.Errors);
    }

    [Fact]
    public async Task ValidatingAsync_ContentTypeIsCreatableWithoutContainedPart_NotFail()
    {
        SetupBlogWithBlogPostContainedType(creatable: true);

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Empty(context.ContentValidateResult.Errors);
    }

    [Fact]
    public async Task ValidatingAsync_CreatableTypeHasEmptyContainedPart_NotFail()
    {
        SetupBlogWithBlogPostContainedType(creatable: true);

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        contentItem.Alter<ContainedPart>(p =>
        {
            p.ListContentItemId = string.Empty;
            p.ListContentType = string.Empty;
        });

        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.Empty(context.ContentValidateResult.Errors);
    }

    [Fact]
    public async Task ValidatingAsync_NotCreatableTypeHasPartialContainedPartData_Failss()
    {
        SetupBlogWithBlogPostContainedType(creatable: false);

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        contentItem.Alter<ContainedPart>(p =>
        {
            p.ListContentItemId = string.Empty;
            p.ListContentType = "Blog";
        });

        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.False(context.ContentValidateResult.Succeeded);
    }

    [Fact]
    public async Task ValidatingAsync_TypeContainedByNamedListPart_Fails()
    {
        SetupBlogWithBlogPostContainedType(namedListPart: true);

        var contentItem = new ContentItem { ContentType = "BlogPost" };
        contentItem.Alter<ContainedPart>(p =>
        {
            p.ListContentItemId = string.Empty;
            p.ListContentType = "Blog";
        });

        var context = new ValidateContentContext(contentItem);

        await _handler.ValidatingAsync(context);

        Assert.False(context.ContentValidateResult.Succeeded);
    }

    private void SetupBlogWithBlogPostContainedType(bool creatable = false, bool namedListPart = false)
    {
        var listPartSettings = new JsonObject
        {
            [nameof(ListPartSettings)] = JsonSerializer.SerializeToNode(new ListPartSettings
            {
                ContainedContentTypes = ["BlogPost"],
            }),
        };

        var listPart = new ContentPartDefinition(nameof(ListPart));

        ContentTypePartDefinition[] blogParts = namedListPart
            ? [new(nameof(ListPart), listPart, []), new("Posts", listPart, listPartSettings)]
            : [new(nameof(ListPart), listPart, listPartSettings)];

        var blogTypeDef = new ContentTypeDefinition(
            "Blog",
            "Blog",
            blogParts,
            new JsonObject());

        var blogPostTypeSettings = new JsonObject();

        if (creatable)
        {
            blogPostTypeSettings[nameof(ContentTypeSettings)] = JsonSerializer.SerializeToNode(new ContentTypeSettings
            {
                Creatable = true,
            });
        }

        var blogPostTypeDef = new ContentTypeDefinition(
            "BlogPost",
            "Blog Post",
            [],
            blogPostTypeSettings);

        _contentDefinitionManager
            .Setup(m => m.ListTypeDefinitionsAsync())
            .ReturnsAsync([blogTypeDef, blogPostTypeDef]);
    }
}
