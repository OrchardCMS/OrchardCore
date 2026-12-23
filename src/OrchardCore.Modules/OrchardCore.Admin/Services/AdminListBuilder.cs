using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement;
using OrchardCore.Navigation;

namespace OrchardCore.Admin.Services;

internal sealed class AdminListBuilder
{
    private readonly AdminListLayoutResolver _layoutResolver;
    private readonly IAdminListColumnsBuilder _columnsBuilder;
    private readonly IOptionsMonitor<AdminListOptions> _options;
    private readonly ILogger _logger;
    private readonly AdminListRowBuilder _rowBuilder;

    public AdminListBuilder(
        AdminListLayoutResolver layoutResolver,
        IAdminListColumnsBuilder columnsBuilder,
        IOptionsMonitor<AdminListOptions> options,
        ILogger<AdminListBuilder> logger,
        AdminListRowBuilder rowBuilder)
    {
        _layoutResolver = layoutResolver;
        _columnsBuilder = columnsBuilder;
        _options = options;
        _logger = logger;
        _rowBuilder = rowBuilder;
    }

    public async Task BuildAsync(AdminListViewModel list, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        cancellationToken.ThrowIfCancellationRequested();

        // The list is already built.
        if (list.Rows is not null)
        {
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(list.Name);

        var requestedLayout = list.Layout;
        if (requestedLayout.HasValue && !Enum.IsDefined(requestedLayout.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(list), requestedLayout, "An admin list layout must be List or Grid.");
        }

        var layout = requestedLayout ?? AdminListLayout.List;
        var resolvesLayout = !requestedLayout.HasValue;
        var allowUserSelection = _options.CurrentValue.AllowUserSelection;
        AdminListColumnsContext columns = null;

        async Task<AdminListColumnsContext> BuildColumnsAsync()
        {
            var result = await _columnsBuilder.BuildColumnsAsync(
                list.Name,
                list.Columns ?? [],
                list.Data,
                cancellationToken);

            if (result.Columns.Count == 0)
            {
                _logger.LogWarning("No columns were declared for the '{ListName}' admin list, so it can only be rendered with the '{Layout}' layout.", list.Name, AdminListLayout.List);
            }

            return result;
        }

        if (resolvesLayout)
        {
            if (allowUserSelection)
            {
                columns = await BuildColumnsAsync();
                layout = columns.Columns.Count > 0
                    ? _layoutResolver.GetLayout(list.Name)
                    : AdminListLayout.List;
            }
            else
            {
                layout = _layoutResolver.GetLayout(list.Name);
            }
        }

        var isList = layout == AdminListLayout.List;

        if (columns == null && (!isList || (allowUserSelection && list.ShowLayoutSelector)))
        {
            columns = await BuildColumnsAsync();
        }

        var hasColumns = columns?.Columns.Count > 0;

        if (!hasColumns)
        {
            layout = AdminListLayout.List;
            isList = true;
        }

        var displayType = isList
            ? OrchardCoreConstants.DisplayType.SummaryAdmin
            : OrchardCoreConstants.DisplayType.SummaryAdminGrid;

        list.Layout = layout;
        list.Rows = list.Source is not null
            ? await _rowBuilder.BuildAsync(list.Source, list.ItemType, displayType, cancellationToken)
            : [];
        list.ShowLayoutSelector &= hasColumns;

        if (columns is not null)
        {
            list.Columns = columns.Columns;
        }

        if (list.Toolbar is null && list.Header is null && list.ShowToolbar)
        {
            list.Toolbar = CreateToolbar(list);
        }
    }

    private static Shape CreateToolbar(AdminListViewModel list)
    {
        var itemsCount = list.Rows.Count;
        var totalItemCount = itemsCount;
        var firstIndex = 0;

        if (list.Pager?.Model is PagerViewModel pager)
        {
            totalItemCount = (int)pager.TotalItemCount;

            if (pager.Page > 1)
            {
                firstIndex = (pager.Page - 1) * pager.PageSize;
            }
        }

        return new Shape(AdminListConstants.ToolbarShapeType, new AdminListToolbarViewModel
        {
            ItemsCount = itemsCount,
            TotalItemCount = totalItemCount,
            StartIndex = itemsCount > 0 ? firstIndex + 1 : 0,
            EndIndex = firstIndex + itemsCount,
            ShowSelectAll = list.ShowSelectAll,
            BulkActions = list.BulkActions,
            Actions = list.ToolbarActions,
        });
    }
}
