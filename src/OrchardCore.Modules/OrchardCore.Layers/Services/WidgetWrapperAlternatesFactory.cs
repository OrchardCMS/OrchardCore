using OrchardCore.DisplayManagement;

namespace OrchardCore.Layers.Services;

internal static class WidgetWrapperAlternatesFactory
{
    private static readonly AlternateCache<(string ContentType, string Zone)> s_wrapper = new(static key =>
    [
        // Widget_Wrapper__[ContentType] e.g. Widget_Wrapper__HtmlWidget
        $"Widget_Wrapper__{key.ContentType}",
        // Widget_Wrapper__Zone__[Zone] e.g. Widget_Wrapper__Zone__Sidebar
        $"Widget_Wrapper__Zone__{key.Zone}",
    ]);

    public static AlternateSet GetAlternates(string contentType, string zone)
        => s_wrapper.Get((contentType, zone));
}
