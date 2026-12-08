using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Title.Models;

namespace OrchardCore.Title.ViewModels;

public class TitlePartViewModel
{
    public string Title { get; set; }

    [BindNever]
    public ContentItem ContentItem { get; set; }

    [BindNever]
    public TitlePart TitlePart { get; set; }

    [BindNever]
    public TitlePartSettings Settings { get; set; }

    [BindNever]
    public ContentTypePartDefinition TypePartDefinition { get; set; }

    /// <summary>
    /// Gets the display name given to the part by the content type or the content part definition,
    /// or <see langword="null"/> when neither renames it.
    /// </summary>
    public string GetCustomDisplayName()
    {
        if (TypePartDefinition is null)
        {
            return null;
        }

        var displayName = TypePartDefinition.GetSettings<ContentTypePartSettings>().DisplayName;

        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = TypePartDefinition.PartDefinition?.GetSettings<ContentPartSettings>().DisplayName;
        }

        return string.IsNullOrWhiteSpace(displayName) ? null : displayName;
    }
}
