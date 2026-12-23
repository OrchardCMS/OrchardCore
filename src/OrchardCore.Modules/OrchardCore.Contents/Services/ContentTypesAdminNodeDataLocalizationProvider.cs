using OrchardCore.AdminMenu.Services;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Contents.AdminNodes;
using OrchardCore.Localization.Data;

namespace OrchardCore.Contents.Services;

public class ContentTypesAdminNodeDataLocalizationProvider : AdminNodeDataLocalizationProvider
{
    private readonly IContentDefinitionManager _contentDefinitionManager;

    public ContentTypesAdminNodeDataLocalizationProvider(
        IAdminMenuAccessor adminMenuRetrieval,
        IContentDefinitionManager contentDefinitionManager)
        : base(adminMenuRetrieval)
    {
        _contentDefinitionManager = contentDefinitionManager;
    }

    public override async Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync()
    {
        var adminMenuList = await GetAdminMenusAsync();
        var contentTypeDefinitions = await _contentDefinitionManager.ListTypeDefinitionsAsync();

        // The menu items show the current display names of the content types, not the ones stored in the node when it was
        // saved. All the content types of the node are listed, whereas the menu only shows the ones the user can list.
        return adminMenuList.SelectMany(m => GetNodes<ContentTypesAdminNode>(m)
            .SelectMany(n => contentTypeDefinitions.Where(n.IncludesContentType))
            .Select(d => new DataLocalizedString(OrchardCore.AdminMenu.DataLocalizationContext.AdminMenu(m.Name), d.DisplayName, string.Empty))
        );
    }
}
