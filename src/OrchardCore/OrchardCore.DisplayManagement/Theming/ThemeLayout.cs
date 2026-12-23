namespace OrchardCore.DisplayManagement.Theming;

/// <summary>
/// This class represents a precompiled _Layout.cshtml view that renders a
/// Layout shape and the View's body in its Content zone.
///
/// 1- Views look for any _ViewStart.cshtml
/// 2- <see cref="ThemingViewsFeatureProvider"/> has registered <see cref="ThemeViewStart"/> as the top one
/// 3- <see cref="ThemeViewStart"/> then set a special Layout filename as the default View's Layout.
/// 4- <see cref="ThemingViewsFeatureProvider"/> has registered <see cref="ThemeLayout"/> for this special filename.
/// 5- <see cref="ThemeLayout"/> evaluates the Body of the view, and renders a Layout shape with this Body in the Content zone.
/// </summary>
public class ThemeLayout : Razor.RazorPage<object>
{
    public override async Task ExecuteAsync()
    {
        // The View's body is rendered.
        var body = RenderLayoutBody();

        if (ThemeLayout is not { } layout)
        {
            Write(body);

            return;
        }

        try
        {
            // Then is added to the Content zone of the Layout shape.
            await RenderZoneAsync(layout.GetOrAddZone("Content").Add(body));

            // The zones are rendered before the layout, so that the resources they need are known when the layout
            // renders the head of the page. Rendering a zone can create other ones.
            for (var i = 0; i < layout.Zones.Count; i++)
            {
                await RenderZoneAsync(layout.Zones[i]);
            }

            await DisplayAsync(layout);
        }
        catch
        {
            // Let an error handler render with the same layout, without the failed body and zones.
            layout.ClearZones();

            throw;
        }
    }

    private async ValueTask RenderZoneAsync(Shape zone)
    {
        if (zone.HasItems)
        {
            zone.Content ??= await CaptureAsync(zone);
        }
    }
}
