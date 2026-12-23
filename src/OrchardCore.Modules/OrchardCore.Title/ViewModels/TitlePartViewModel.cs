using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentManagement.Utilities;
using OrchardCore.Title.Models;

namespace OrchardCore.Title.ViewModels;

public class TitlePartViewModel : IContent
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
    /// A name that is blank or equal to the default one, which a content type may store, doesn't rename
    /// the part.
    /// </remarks>
    public string GetCustomDisplayName()
    {
        if (TypePartDefinition?.PartDefinition is null)
        {
            return null;
        }

        // "Title" for every TitlePart: a named part changes the name of the type part definition, not
        // PartDefinition.Name, which stays "TitlePart". It is the name ContentPartDefinition.DisplayName() falls back to,
        // and content types can store a copy of it, made when the settings of the part were saved on the type.
        var defaultDisplayName = TypePartDefinition.PartDefinition.Name.TrimEndString("Part");

        var displayName = TypePartDefinition.GetSettings<ContentTypePartSettings>().DisplayName;

        if (IsCustom(displayName))
        {
            return displayName;
        }

        // The content type doesn't rename the part, but it may store "Title" from before the part was renamed,
        // so the part's own display name decides.
        displayName = TypePartDefinition.PartDefinition.GetSettings<ContentPartSettings>().DisplayName;

        return IsCustom(displayName) ? displayName : null;

        bool IsCustom(string name)
            => !string.IsNullOrWhiteSpace(name) && !string.Equals(name, defaultDisplayName, StringComparison.Ordinal);
    }
}
