using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Contents.AuditTrail.ViewModels;

/// <summary>
/// The model of the page that shows a version of a content item recorded in the audit trail.
/// </summary>
public class AuditTrailContentDisplayViewModel
{
    public ContentItem ContentItem { get; set; }

    public int VersionNumber { get; set; }

    public Shape Editor { get; set; }
}
