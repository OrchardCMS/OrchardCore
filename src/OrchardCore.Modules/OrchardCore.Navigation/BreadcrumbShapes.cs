using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Mvc.Utilities;

namespace OrchardCore.Navigation;

public sealed class BreadcrumbShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("Breadcrumb")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;
                var name = shape.GetModel<BreadcrumbViewModel>().Name;

                shape.Classes.Add("oc-breadcrumb");
                shape.Classes.Add("breadcrumb-" + name.HtmlClassify());

                // Breadcrumb__[Name] e.g. Breadcrumb-ContentsEdit.cshtml
                // Breadcrumb_[DisplayType] e.g. Breadcrumb.DetailAdmin.cshtml
                // Breadcrumb_[DisplayType]__[Name] e.g. Breadcrumb-ContentsEdit.DetailAdmin.cshtml
                shape.AddAlternates(BreadcrumbAlternatesFactory.GetBreadcrumbAlternates(name, shape.DisplayType));
            });

        builder.Describe("BreadcrumbItem")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;
                var item = shape.GetModel<BreadcrumbItemViewModel>();

                // BreadcrumbItem__[Name] e.g. BreadcrumbItem-ContentsEdit.cshtml
                // BreadcrumbItem__[Id] e.g. BreadcrumbItem-Dashboard.cshtml
                // BreadcrumbItem__[Name]__[Id] e.g. BreadcrumbItem-ContentsEdit-ContentItem.cshtml
                // BreadcrumbItem_[DisplayType]__[Name]__[Id] e.g. BreadcrumbItem-ContentsEdit-ContentItem.DetailAdmin.cshtml
                shape.AddAlternates(BreadcrumbAlternatesFactory.GetBreadcrumbItemAlternates(item.Breadcrumb?.Name, item.Item?.Id, shape.DisplayType));
            });

        return ValueTask.CompletedTask;
    }
}
