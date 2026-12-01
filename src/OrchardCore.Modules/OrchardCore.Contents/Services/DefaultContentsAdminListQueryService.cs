using Dapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Contents.ViewModels;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Modules;
using YesSql;
using YesSql.Filters.Nodes;
using YesSql.Services;

namespace OrchardCore.Contents.Services;

public sealed class DefaultContentsAdminListQueryService : IContentsAdminListQueryService
{
    private static readonly string[] s_operators = ["OR", "AND", "||", "&&"];

    private readonly ISession _session;
    private readonly IServiceProvider _serviceProvider;
    private readonly IEnumerable<IContentsAdminListFilter> _contentsAdminListFilters;
    private readonly ContentsAdminListFilterOptions _contentsAdminListFilterOptions;
    private readonly ILogger _logger;

    public DefaultContentsAdminListQueryService(
        ISession session,
        IServiceProvider serviceProvider,
        IEnumerable<IContentsAdminListFilter> contentsAdminListFilters,
        IOptions<ContentsAdminListFilterOptions> contentsAdminListFilterOptions,
        ILogger<DefaultContentsAdminListQueryService> logger)
    {
        _session = session;
        _serviceProvider = serviceProvider;
        _contentsAdminListFilters = contentsAdminListFilters;
        _contentsAdminListFilterOptions = contentsAdminListFilterOptions.Value;
        _logger = logger;
    }

    public Task<IQuery<ContentItem>> QueryAsync(ContentOptionsViewModel model, IUpdateModel updater)
        => ApplyAsync(model, updater, _session.Query<ContentItem>());

    /// <inheritdoc />
    public async Task<ContentsAdminListPage> QueryGroupedAsync(ContentOptionsViewModel model, IUpdateModel updater,
        IContentsAdminListGroupingProvider provider, int skip, int take, int maxPagedCount = 0, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegative(take);
        ArgumentOutOfRangeException.ThrowIfNegative(maxPagedCount);

        if (_session is not Session session)
        {
            throw new NotSupportedException("Database-side content grouping requires a YesSql session.");
        }

        var store = _session.Store;
        var configuration = store.Configuration;
        var builder = configuration.SqlDialect.CreateBuilder(configuration.TablePrefix);
        // Own the public query state so the existing filter pipeline can compose the SQL without executing it.
        var state = new QueryState(builder, store, collection: null);
        var indexQuery = ((IQuery)new DefaultQuery(session, state, compiledQuery: null)).ForIndex<ContentItemIndex>();
        var projection = new ContentItemIndexQuery(indexQuery);
        projection.EnsureOwnership(await ApplyAsync(model, updater, projection));
        state.FlushFilters();

        var alias = state.GetTypeAlias(typeof(ContentItemIndex));
        var context = new ContentsAdminListGroupingContext(store, builder, alias);
        var key = provider.GetKeySql(context);
        var documentId = context.ContentColumn(nameof(ContentItemIndex.DocumentId));
        var title = context.ContentColumn(nameof(ContentItemIndex.DisplayText));
        var order = builder.HasOrder ? $"{string.Concat(builder.GetOrders())}, {documentId}" : documentId;
        builder.ClearOrder();

        var countBuilder = builder.Clone();
        countBuilder.Selector($"count(distinct {documentId})");
        await _session.FlushAsync(cancellationToken);
        var connection = await _session.CreateConnectionAsync(cancellationToken);
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countBuilder.ToSqlString(),
            countBuilder.Parameters, _session.CurrentTransaction, cancellationToken: cancellationToken));
        var totalCount = maxPagedCount > 0 ? Math.Min(count, maxPagedCount) : count;
        take = Math.Min(take, Math.Max(0, totalCount - skip));
        if (take == 0)
        {
            return new ContentsAdminListPage { TotalCount = totalCount };
        }

        builder.Selector($"""
            {documentId} AS oc_document_id, {title} AS oc_title, {key} AS oc_key,
            row_number() over (order by {order}) AS oc_sort,
            row_number() over (partition by {documentId} order by {order}) AS oc_duplicate
            """);
        const string partition = "oc_key, case when oc_key is null then oc_document_id else 0 end";
        var indexTable = builder.FormatTable(configuration.TableNameConvention.GetIndexTable(typeof(ContentItemIndex), collection: null), configuration.Schema);
        string Column(string name) => configuration.SqlDialect.QuoteForColumnName(name);
        var sql = $"""
            WITH oc_ranked AS (
                {builder.ToSqlString()}
            ), oc_matches AS (
                SELECT oc_document_id, oc_title, oc_key, oc_sort FROM oc_ranked WHERE oc_duplicate = 1
            ), oc_groups AS (
                SELECT oc_document_id, oc_sort,
                    first_value(oc_key) over (partition by {partition} order by oc_sort) AS oc_key,
                    min(oc_sort) over (partition by {partition}) AS oc_group_order,
                    count(*) over (partition by {partition}) AS oc_group_count,
                    first_value(oc_title) over (partition by {partition} order by oc_sort) AS oc_group_title
                FROM oc_matches
            ), oc_page AS (
                SELECT oc_document_id, oc_key, oc_group_count, oc_group_title,
                    row_number() over (order by oc_group_order, oc_sort) AS oc_row
                FROM oc_groups
            )
            SELECT i.*, p.oc_key AS {Column(nameof(GroupedIndex.GroupKey))},
                p.oc_group_count AS {Column(nameof(GroupedIndex.GroupCount))},
                p.oc_group_title AS {Column(nameof(GroupedIndex.GroupTitle))}
            FROM oc_page p INNER JOIN {indexTable} i ON i.{Column(nameof(ContentItemIndex.DocumentId))} = p.oc_document_id
            WHERE p.oc_row > @oc_skip AND p.oc_row <= @oc_end
            ORDER BY p.oc_row
            """;
        var parameters = new DynamicParameters(builder.Parameters);
        parameters.Add("oc_skip", skip);
        parameters.Add("oc_end", (long)skip + take);
        if (configuration.Logger.IsEnabled(LogLevel.Debug))
        {
            configuration.Logger.LogDebug("Grouped content page: {Sql}", sql);
        }
        var rows = await connection.QueryAsync<GroupedIndex>(new CommandDefinition(sql, parameters,
            _session.CurrentTransaction, cancellationToken: cancellationToken));
        var groups = new List<AdminListGroup>();
        foreach (var group in rows.GroupBy(row => provider.GetGroupKey(row.GroupKey, row.DocumentId), StringComparer.Ordinal))
        {
            var first = group.First();
            groups.Add(new AdminListGroup
            {
                Key = group.Key,
                Title = await provider.GetTitleAsync(first.GroupKey, first.GroupTitle, cancellationToken),
                TotalCount = first.GroupCount,
                Source = group.Cast<ContentItemIndex>().ToArray(),
            });
        }

        return new ContentsAdminListPage { TotalCount = totalCount, Groups = groups };
    }

    private sealed class GroupedIndex : ContentItemIndex
    {
        public string GroupKey { get; set; }
        public string GroupTitle { get; set; }
        public int GroupCount { get; set; }
    }

    private async Task<IQuery<ContentItem>> ApplyAsync(ContentOptionsViewModel model, IUpdateModel updater, IQuery<ContentItem> query)
    {
        ArgumentNullException.ThrowIfNull(model);

        DefaultTermNode defaultTermNode = null;
        string defaultTermName = null;
        OperatorNode defaultOperator = null;

        var hasFilterResult = model.FilterResult is not null;

        if (hasFilterResult)
        {
            defaultTermNode = model.FilterResult
                .OfType<DefaultTermNode>()
                .FirstOrDefault();

            if (defaultTermNode is not null)
            {
                defaultTermName = defaultTermNode.TermName;
                defaultOperator = defaultTermNode.Operation;

                var value = defaultTermNode.ToString();
                if (_contentsAdminListFilterOptions.UseExactMatch
                    && !s_operators.Any(op => value.Contains(op, StringComparison.Ordinal)))
                {
                    // Use an unary operator based on a full quoted string.
                    defaultOperator = new UnaryNode(value.Trim('"'), OperateNodeQuotes.Double);
                }

                var selectedContentType = GetSelectedContentType(model);
                if (selectedContentType is not null)
                {
                    defaultTermName = GetDefaultTermName(selectedContentType);
                }

                if (defaultTermName != defaultTermNode.TermName || defaultOperator != defaultTermNode.Operation)
                {
                    model.FilterResult.TryRemove(defaultTermNode.TermName);
                    model.FilterResult.TryAddOrReplace(new DefaultTermNode(defaultTermName, defaultOperator));
                }
            }
        }

        if (hasFilterResult)
        {
            query = await model.FilterResult.ExecuteAsync(new ContentQueryContext(_serviceProvider, query));
        }

        // After the 'q=xx' filters have been applied, allow the secondary filter providers to also parse other values for filtering.
        await _contentsAdminListFilters
            .InvokeAsync((filter, model, query, updater) => filter.FilterAsync(model, query, updater), model, query, updater, _logger);

        if (hasFilterResult &&
            defaultTermNode is not null &&
            (defaultTermName != defaultTermNode?.TermName || defaultOperator != defaultTermNode?.Operation))
        {
            // Restore the original 'defaultTermNode'.
            model.FilterResult.TryRemove(defaultTermName);
            model.FilterResult.TryAddOrReplace(defaultTermNode);
        }

        return query;
    }

    private static string GetSelectedContentType(ContentOptionsViewModel model)
    {
        if (string.IsNullOrEmpty(model.SelectedContentType))
        {
            var typeTermNode = model.FilterResult.OfType<ContentTypeFilterNode>().FirstOrDefault();
            if (typeTermNode is not null)
            {
                return typeTermNode.Operation.ToString();
            }

            var stereotypeTermNode = model.FilterResult.OfType<StereotypeFilterNode>().FirstOrDefault();
            if (stereotypeTermNode is not null)
            {
                return stereotypeTermNode.Operation.ToString();
            }

            return null;
        }

        return model.SelectedContentType;
    }

    private string GetDefaultTermName(string selectedContentType)
    {
        if (_contentsAdminListFilterOptions.DefaultTermNames.TryGetValue(selectedContentType, out var termName))
        {
            return termName;
        }

        return ContentsAdminListFilterOptions.DefaultTermName;
    }
}
