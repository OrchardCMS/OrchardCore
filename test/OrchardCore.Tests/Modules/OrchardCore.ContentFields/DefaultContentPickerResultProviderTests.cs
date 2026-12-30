using System.Text.Encodings.Web;
using Fluid.Values;
using Moq;
using OrchardCore.ContentFields.Services;
using OrchardCore.ContentLocalization;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Liquid;
using YesSql;
using YesSql.Provider.Sqlite;
using YesSql.Sql;
using ContentMigrations = OrchardCore.ContentManagement.Records.Migrations;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentFields;

public class DefaultContentPickerResultProviderTests : IAsyncLifetime
{
    private IStore _store;
    private string _tempFilename;

    public async ValueTask InitializeAsync()
    {
        _tempFilename = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _store = await StoreFactory.CreateAndInitializeAsync(
            new Configuration().UseSqLite($"Data Source={_tempFilename};Cache=Shared"));

        await using (var session = _store.CreateSession())
        {
            await new ContentMigrations(Mock.Of<IContentDefinitionManager>())
            {
                SchemaBuilder = new SchemaBuilder(_store.Configuration, await session.BeginTransactionAsync()),
            }.CreateAsync();
            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        _store.RegisterIndexes<ContentItemIndexProvider>();

        await using (var session = _store.CreateSession())
        {
            foreach (var (type, text) in new[] { ("BlogPost", "Orchard"), ("Article", "Pie"), ("Secret", "Orchard") })
            {
                await session.SaveAsync(new ContentItem
                {
                    ContentItemId = $"{type}-{text}",
                    ContentType = type,
                    DisplayText = text,
                    Latest = true,
                }, cancellationToken: TestContext.Current.CancellationToken);
            }

            await session.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    public ValueTask DisposeAsync()
    {
        _store?.Dispose();
        _store = null;

        if (_tempFilename != null && File.Exists(_tempFilename))
        {
            try
            {
                File.Delete(_tempFilename);
            }
            catch
            {
            }
        }

        return ValueTask.CompletedTask;
    }

    [Theory]
    [InlineData("orchard", new[] { "BlogPost-Orchard" })]
    [InlineData("ORCH", new[] { "BlogPost-Orchard" })]
    [InlineData("blogpost", new[] { "BlogPost-Orchard" })]
    [InlineData("ARTI", new[] { "Article-Pie" })]
    [InlineData("O_chard", new string[0])]
    [InlineData("secret", new string[0])]
    [InlineData("missing", new string[0])]
    [InlineData("", new[] { "Article-Pie", "BlogPost-Orchard" })]
    public async Task Search_Text_IgnoresCase(string text, string[] expected)
    {
        var contentManager = new Mock<IContentManager>();
        contentManager
            .Setup(manager => manager.PopulateAspectAsync(It.IsAny<IContent>(), It.IsAny<CultureAspect>()))
            .ReturnsAsync((IContent _, CultureAspect aspect) => aspect);

        var templateManager = new Mock<ILiquidTemplateManager>();
        templateManager
            .Setup(manager => manager.RenderStringAsync(
                It.IsAny<string>(), It.IsAny<TextEncoder>(), It.IsAny<object>(), It.IsAny<IEnumerable<KeyValuePair<string, FluidValue>>>()))
            .ReturnsAsync((string _, TextEncoder _, object model, IEnumerable<KeyValuePair<string, FluidValue>> _) => ((ContentItem)model).DisplayText);

        await using var session = _store.CreateSession();
        var provider = new DefaultContentPickerResultProvider(
            contentManager.Object, Mock.Of<IContentDefinitionManager>(), session, templateManager.Object);

        var results = await provider.Search(new ContentPickerSearchContext
        {
            Query = text,
            ContentTypes = ["BlogPost", "Article"],
            PartFieldDefinition = new ContentPartFieldDefinition(new ContentFieldDefinition("ContentPickerField"), "Field", []),
        });

        Assert.Equal(expected, results.Select(result => result.ContentItemId).Order(StringComparer.Ordinal));
    }
}
