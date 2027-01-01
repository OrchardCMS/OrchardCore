using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentTypes;
using OrchardCore.Localization.Data;

namespace OrchardCore.Contents.Services;

public class ContentTypeDataLocalizationProvider : ILocalizationDataProvider
{
    private readonly IContentDefinitionManager _contentDefinitionManager;

    public ContentTypeDataLocalizationProvider(IContentDefinitionManager contentDefinitionManager)
    {
        _contentDefinitionManager = contentDefinitionManager;
    }

    public async Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync()
        => (await _contentDefinitionManager.ListTypeDefinitionsAsync())
            .SelectMany(GetDisplayNames)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name => new DataLocalizedString(DataLocalizationContext.ContentType, name, string.Empty));

    // The categories and the display names of the parts are localized with the same context as the display names of the
    // content types.
    private static IEnumerable<string> GetDisplayNames(ContentTypeDefinition typeDefinition)
    {
        yield return typeDefinition.DisplayName;
        yield return typeDefinition.GetSettings<ContentTypeSettings>().Category?.Trim();

        foreach (var part in typeDefinition.Parts)
        {
            // The part holding the fields of the content type is displayed with the name of the type.
            if (part.PartDefinition.Name == typeDefinition.Name)
            {
                continue;
            }

            // The content type can name the part differently, and both names are displayed.
            yield return part.DisplayName();
            yield return part.PartDefinition.DisplayName();
        }
    }
}
