namespace OrchardCore.ContentTypes;

/// <summary>
/// The names of the cookies used by the content types admin, bound from the <c>OrchardCore:Cookies:ContentTypes</c>
/// section, or from the <c>OrchardCore:{TenantName}:Cookies:ContentTypes</c> section for a single tenant.
/// </summary>
/// <remarks>
/// A name that is not configured, or is empty, gets its default value.
/// </remarks>
public sealed class ContentTypesCookieOptions
{
    /// <summary>
    /// The default name of the cookie remembering that a user groups the content types by category.
    /// </summary>
    public const string DefaultListGrouping = "orchardcore_content_types_grouping";

    /// <summary>
    /// Gets or sets the name of the cookie remembering that a user groups the content types by category.
    /// Defaults to <c>orchardcore_content_types_grouping</c>.
    /// </summary>
    public string ListGrouping { get; set; }
}
