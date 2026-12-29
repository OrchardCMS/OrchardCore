using Dapper;
using OrchardCore.Data.Documents;
using OrchardCore.Layers.Models;
using OrchardCore.Rules;
using YesSql;
using YesSql.Provider.Sqlite;

namespace OrchardCore.Tests.Modules.OrchardCore.Layers;

/// <summary>
/// The document moved from the OrchardCore.Layers assembly to OrchardCore.Layers.Core. YesSql finds a document by its
/// type name, which includes its assembly by default, so these tests guard the layers stored before the move.
/// </summary>
public sealed class LayersDocumentStorageTests : IAsyncLifetime
{
    private const string StoredTypeName = "OrchardCore.Layers.Models.LayersDocument, OrchardCore.Layers";
    private const string LayersJson = """{"Layers":[{"Name":"Always","Description":"Stored description","LayerRule":{"ConditionId":"rule","Conditions":[]}}],"Identifier":"id1"}""";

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
    public async Task GetOrCreateImmutableAsync_LayersStoredByOriginalAssembly_LoadsLayers()
    {
        await InsertDocumentAsync();

        var layer = Assert.Single((await LoadAsync<LayersDocument>()).Layers);

        Assert.Equal("Always", layer.Name);
        Assert.Equal("Stored description", layer.Description);
        Assert.Equal("rule", layer.LayerRule.ConditionId);
    }

    [Fact]
    public async Task UpdateAsync_LayersStoredByOriginalAssembly_UpdatesSameDocument()
    {
        await InsertDocumentAsync();

        await using (var session = _store.CreateSession())
        {
            var documentStore = new DocumentStore(session);
            var document = await documentStore.GetOrCreateMutableAsync<LayersDocument>();
            document.Layers.Add(new Layer { Name = "Homepage", LayerRule = new Rule() });
            await documentStore.UpdateAsync(document, _ => Task.CompletedTask);
            await documentStore.CommitAsync();
        }

        Assert.Equal(["Always", "Homepage"], (await LoadAsync<LayersDocument>()).Layers.Select(layer => layer.Name));

        // The stored type name doesn't change, so a site can also go back to a version without the core assembly.
        await using var connection = _store.Configuration.ConnectionFactory.CreateConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        Assert.Equal([StoredTypeName], await connection.QueryAsync<string>("SELECT Type FROM Document"));
    }

    [Fact]
    public async Task TypeNames_DerivedDocument_DoesNotShareStoredName()
    {
        await InsertDocumentAsync();

        // A module can derive from the document, e.g. to store drafts, which must never be mixed with the live layers.
        Assert.Empty((await LoadAsync<DraftLayersDocument>()).Layers);
        Assert.NotEqual(_store.TypeNames[typeof(LayersDocument)], _store.TypeNames[typeof(DraftLayersDocument)]);
    }

    private async Task<T> LoadAsync<T>() where T : class, new()
    {
        await using var session = _store.CreateSession();
        var (_, document) = await new DocumentStore(session).GetOrCreateImmutableAsync<T>();

        return document;
    }

    private async Task InsertDocumentAsync()
    {
        await using var connection = _store.Configuration.ConnectionFactory.CreateConnection();
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await connection.ExecuteAsync(
            "INSERT INTO Document (Id, Type, Content, Version) VALUES (1000, @type, @content, 1)",
            new { type = StoredTypeName, content = LayersJson });
    }

    public sealed class DraftLayersDocument : LayersDocument;
}
