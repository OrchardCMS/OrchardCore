using Dapper;
using OrchardCore.Data.Documents;
using OrchardCore.Templates.Models;
using YesSql;
using YesSql.Provider.Sqlite;

namespace OrchardCore.Tests.Modules.OrchardCore.Templates;

/// <summary>
/// The documents moved from the OrchardCore.Templates assembly to OrchardCore.Templates.Core. YesSql finds a document
/// by its type name, which includes its assembly by default, so these tests guard the templates stored before the move.
/// </summary>
public sealed class TemplatesDocumentStorageTests : IAsyncLifetime
{
    private const string TemplatesJson = """{"Templates":{"Content__Article":{"Content":"<p>Stored</p>","Description":"Stored description"}},"Identifier":"id1"}""";
    private const string OverridesJson = """{"Overrides":{"Content__Article":{"ExtensionId":"TheTheme","RelativePath":"Views/Content-Article.liquid","Hash":"ABC"}},"Identifier":"id1"}""";

    private string _tempFilename;
    private IStore _store;

    public async ValueTask InitializeAsync()
    {
        _tempFilename = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _store = await StoreFactory.CreateAndInitializeAsync(
            new Configuration().UseSqLite($"Data Source={_tempFilename};Cache=Shared;Pooling=False"));
    }

    public ValueTask DisposeAsync()
    {
        _store?.Dispose();
        File.Delete(_tempFilename);

        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task GetOrCreateImmutableAsync_TemplatesStoredByOriginalAssembly_LoadsTemplates()
    {
        await InsertDocumentAsync("OrchardCore.Templates.Models.TemplatesDocument, OrchardCore.Templates", TemplatesJson);

        var document = await LoadAsync<TemplatesDocument>();

        AssertStoredTemplate(document);
    }

    [Fact]
    public async Task GetOrCreateImmutableAsync_AdminTemplatesStoredByOriginalAssembly_LoadsTemplates()
    {
        await InsertDocumentAsync("OrchardCore.Templates.Models.AdminTemplatesDocument, OrchardCore.Templates", TemplatesJson);

        AssertStoredTemplate(await LoadAsync<AdminTemplatesDocument>());

        // The admin templates are not the site templates.
        Assert.Empty((await LoadAsync<TemplatesDocument>()).Templates);
    }

    [Fact]
    public async Task GetOrCreateImmutableAsync_OverridesStoredByOriginalAssembly_LoadsOverrides()
    {
        await InsertDocumentAsync("OrchardCore.Templates.Models.TemplateOverridesDocument, OrchardCore.Templates", OverridesJson);

        Assert.Equal("TheTheme", Assert.Single((await LoadAsync<TemplateOverridesDocument>()).Overrides).Value.ExtensionId);
        Assert.Empty((await LoadAsync<AdminTemplateOverridesDocument>()).Overrides);
    }

    [Fact]
    public async Task GetOrCreateImmutableAsync_AdminOverridesStoredByOriginalAssembly_LoadsOverrides()
    {
        await InsertDocumentAsync("OrchardCore.Templates.Models.AdminTemplateOverridesDocument, OrchardCore.Templates", OverridesJson);

        Assert.Equal("TheTheme", Assert.Single((await LoadAsync<AdminTemplateOverridesDocument>()).Overrides).Value.ExtensionId);
        Assert.Empty((await LoadAsync<TemplateOverridesDocument>()).Overrides);
    }

    [Fact]
    public async Task UpdateAsync_TemplatesStoredByOriginalAssembly_UpdatesSameDocument()
    {
        await InsertDocumentAsync("OrchardCore.Templates.Models.TemplatesDocument, OrchardCore.Templates", TemplatesJson);

        await using (var session = _store.CreateSession())
        {
            var documentStore = new DocumentStore(session);
            var document = await documentStore.GetOrCreateMutableAsync<TemplatesDocument>();
            document.Templates["Layout"] = new Template { Content = "New" };
            await documentStore.UpdateAsync(document, _ => Task.CompletedTask);
            await documentStore.CommitAsync();
        }

        Assert.Equal(["Content__Article", "Layout"], (await LoadAsync<TemplatesDocument>()).Templates.Keys.Order());

        // The stored type name doesn't change, so a site can also go back to a version without the core assembly.
        Assert.Equal(["OrchardCore.Templates.Models.TemplatesDocument, OrchardCore.Templates"], await GetStoredTypesAsync());
    }

    [Fact]
    public async Task TypeNames_DerivedDocument_DoesNotShareStoredName()
    {
        await InsertDocumentAsync("OrchardCore.Templates.Models.TemplatesDocument, OrchardCore.Templates", TemplatesJson);

        // A module can derive from the document, e.g. to store drafts, which must never be mixed with the published templates.
        Assert.Empty((await LoadAsync<DraftTemplatesDocument>()).Templates);
        Assert.NotEqual(_store.TypeNames[typeof(TemplatesDocument)], _store.TypeNames[typeof(DraftTemplatesDocument)]);
    }

    private static void AssertStoredTemplate(TemplatesDocument document)
    {
        var (name, template) = Assert.Single(document.Templates);
        Assert.Equal("Content__Article", name);
        Assert.Equal("<p>Stored</p>", template.Content);
        Assert.Equal("Stored description", template.Description);
    }

    private async Task<T> LoadAsync<T>() where T : class, new()
    {
        await using var session = _store.CreateSession();
        var (_, document) = await new DocumentStore(session).GetOrCreateImmutableAsync<T>();

        return document;
    }

    private async Task InsertDocumentAsync(string type, string content)
    {
        await using var connection = _store.Configuration.ConnectionFactory.CreateConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await connection.ExecuteAsync(
            "INSERT INTO Document (Id, Type, Content, Version) VALUES (1000, @type, @content, 1)",
            new { type, content });
    }

    private async Task<IEnumerable<string>> GetStoredTypesAsync()
    {
        await using var connection = _store.Configuration.ConnectionFactory.CreateConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        return await connection.QueryAsync<string>("SELECT Type FROM Document");
    }

    public sealed class DraftTemplatesDocument : TemplatesDocument;
}
