using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement;

namespace OrchardCore.AdminDashboard.ViewModels;

/// <summary>
/// The model of the <c>Dashboard_Wrapper</c> shape, which renders a widget of the admin dashboard.
/// </summary>
public class DashboardWrapper
{
    public ContentItem Dashboard { get; set; }
    public Shape Content { get; set; }
}
