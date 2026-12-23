using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using OrchardCore.Admin.Models;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Admin.TagHelpers;

/// <summary>
/// Creates an AdminList shape from a context,
/// then displays it after collecting child column and layout declarations.
/// </summary>
[HtmlTargetElement("admin-list", Attributes = "context")]
public sealed class AdminListTagHelper : TagHelper
{
    private readonly IShapeRenderer _shapeRenderer;

    /// <summary>
    /// Creates a helper that renders through the standard shape pipeline.
    /// </summary>
    /// <param name="shapeRenderer">The shape renderer.</param>
    public AdminListTagHelper(IShapeRenderer shapeRenderer)
    {
        _shapeRenderer = shapeRenderer;
    }

    /// <summary>
    /// The items, list data and region shapes. The tag creates its AdminList shape, not the controller.
    /// </summary>
    public AdminListContext Context { get; set; }

    /// <summary>
    /// The list identity used by column providers, layout preferences and shape alternates.
    /// Required for every rendering.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Attributes of the rows container, also supplied with rows-* attributes such as rows-id.
    /// </summary>
    [HtmlAttributeName("rows-attributes", DictionaryAttributePrefix = "rows-")]
    public IDictionary<string, string> RowsAttributes { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Whether to build the default toolbar. When omitted, preserves the shape's setting.
    /// </summary>
    public bool? ShowToolbar { get; set; }

    /// <summary>
    /// Whether the default toolbar offers select-all. When omitted, preserves the shape's setting.
    /// </summary>
    public bool? ShowSelectAll { get; set; }

    /// <summary>
    /// Whether to offer layout selection. When omitted, preserves the shape's setting.
    /// </summary>
    public bool? ShowLayoutSelector { get; set; }

    /// <summary>
    /// Optional forced layout. Child layout declarations do not force a layout.
    /// </summary>
    public AdminListLayout? Layout { get; set; }

    /// <summary>
    /// CSS classes for List rows. Layout-specific options can override these.
    /// </summary>
    public string ItemCssClass { get; set; }

    /// <summary>
    /// The localized message displayed when there are no rows.
    /// </summary>
    public IHtmlContent EmptyMessage { get; set; }

    /// <summary>
    /// Bulk actions offered by the default toolbar.
    /// </summary>
    public IList<SelectListItem> BulkActions { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        ArgumentNullException.ThrowIfNull(Context);

        var list = new AdminListViewModel(Context) { Name = Name };

        list.ShowToolbar = ShowToolbar ?? list.ShowToolbar;
        list.ShowSelectAll = ShowSelectAll ?? list.ShowSelectAll;
        list.ShowLayoutSelector = ShowLayoutSelector ?? list.ShowLayoutSelector;
        list.Layout = Layout ?? list.Layout;
        list.ItemCssClass = ItemCssClass ?? list.ItemCssClass;
        list.EmptyMessage = EmptyMessage ?? list.EmptyMessage;
        list.BulkActions = BulkActions ?? list.BulkActions;

        if (RowsAttributes.Count > 0)
        {
            var attributes = new Dictionary<string, string>(list.RowsAttributes ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            foreach (var attribute in RowsAttributes)
            {
                attributes[attribute.Key] = attribute.Value;
            }

            list.RowsAttributes = attributes;
        }

        var columns = new AdminListColumnCollection();
        foreach (var column in list.Columns ?? [])
        {
            columns.Add(column);
        }

        context.Items[typeof(AdminListTagHelper)] = list;
        context.Items[typeof(AdminListColumnTagHelper)] = columns;
        context.Items[typeof(AdminListLayoutTagHelper)] = new HashSet<AdminListLayout>();
        await output.GetChildContentAsync();
        list.Columns = columns;

        output.TagName = null;
        output.Attributes.Clear();
        output.Content.SetHtmlContent(await _shapeRenderer.CaptureAsync(new Shape(AdminListConstants.ShapeType, list)));
    }
}
