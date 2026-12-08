using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentManagement.Utilities;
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
    /// <remarks>
    /// A name that is blank or equal to the default one, which is stored on the content type when the settings
    /// of the part are saved, doesn't rename the part.
    /// </remarks>
    public string GetCustomDisplayName()
    {
        if (TypePartDefinition?.PartDefinition is null)
        {
            return null;
        }

        var defaultDisplayName = TypePartDefinition.PartDefinition.Name.TrimEndString("Part");

        var displayName = TypePartDefinition.GetSettings<ContentTypePartSettings>().DisplayName;

        if (IsCustom(displayName))
        {
            return displayName;
        }

        displayName = TypePartDefinition.PartDefinition.GetSettings<ContentPartSettings>().DisplayName;

        return IsCustom(displayName) ? displayName : null;

        bool IsCustom(string name)
            => !string.IsNullOrWhiteSpace(name) && !string.Equals(name, defaultDisplayName, StringComparison.Ordinal);
    }
}
