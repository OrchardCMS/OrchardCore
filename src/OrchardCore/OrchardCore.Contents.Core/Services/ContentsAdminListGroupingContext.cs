using OrchardCore.ContentManagement.Records;
using YesSql;
using YesSql.Indexes;

namespace OrchardCore.Contents.Services;

/// <summary>
/// Supplies quoted column references and optional index joins for database-side content grouping.
/// </summary>
public sealed class ContentsAdminListGroupingContext
{
    private readonly IStore _store;
    private readonly ISqlBuilder _builder;
    private readonly string _contentAlias;

    /// <summary>
    /// Creates a grouping context for the filtered content index query.
    /// </summary>
    /// <param name="store">The tenant's document store.</param>
    /// <param name="builder">The filtered query's SQL builder.</param>
    /// <param name="contentAlias">The content item index alias.</param>
    public ContentsAdminListGroupingContext(IStore store, ISqlBuilder builder, string contentAlias)
    {
        _store = store;
        _builder = builder;
        _contentAlias = contentAlias;
    }

    /// <summary>
    /// Returns a quoted column reference on the content item index.
    /// </summary>
    /// <param name="column">The column name.</param>
    public string ContentColumn(string column)
        => _builder.FormatColumn(_contentAlias, column, _store.Configuration.Schema, true);

    /// <summary>
    /// Left joins an index with at most one record per document and returns its quoted grouping column.
    /// Missing records remain in the result and have a null key.
    /// </summary>
    /// <typeparam name="TIndex">The single-record map index.</typeparam>
    /// <param name="column">The grouping column name.</param>
    public string LeftJoinColumn<TIndex>(string column) where TIndex : MapIndex
    {
        const string alias = "AdminListGrouping";
        var configuration = _store.Configuration;
        var table = configuration.TableNameConvention.GetIndexTable(typeof(TIndex), collection: null);
        _builder.LeftJoin(table, alias, nameof(ContentItemIndex.DocumentId),
            _contentAlias, nameof(ContentItemIndex.DocumentId), configuration.Schema, alias, _contentAlias);
        return _builder.FormatColumn(alias, column, configuration.Schema, true);
    }
}
