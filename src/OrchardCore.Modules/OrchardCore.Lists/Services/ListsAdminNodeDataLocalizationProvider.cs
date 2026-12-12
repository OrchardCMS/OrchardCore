using OrchardCore.AdminMenu;
using OrchardCore.AdminMenu.Services;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.Lists.AdminNodes;
using OrchardCore.Localization.Data;

namespace OrchardCore.Lists.Services;

public class ListsAdminNodeDataLocalizationProvider : AdminNodeDataLocalizationProvider
{
    private readonly IContentDefinitionManager _contentDefinitionManager;

    public ListsAdminNodeDataLocalizationProvider(
        IAdminMenuAccessor adminMenuAccessor,
        IContentDefinitionManager contentDefinitionManager)
        : base(adminMenuAccessor)
    {
        _contentDefinitionManager = contentDefinitionManager;
    }

    public override async Task<IEnumerable<DataLocalizedString>> GetDescriptorsAsync()
    {
        var descriptors = new List<DataLocalizedString>();

        foreach (var adminMenu in await GetAdminMenusAsync())
        {
            var context = DataLocalizationContext.AdminMenu(adminMenu.Name);

            // The menu only shows the name of the content type as the parent of the content items. The content items are
            // not listed, as their titles are content.
            foreach (var node in GetNodes<ListsAdminNode>(adminMenu).Where(n => n.AddContentTypeAsParent && !string.IsNullOrEmpty(n.ContentType)))
            {
                var contentTypeDefinition = await _contentDefinitionManager.GetTypeDefinitionAsync(node.ContentType);

                if (contentTypeDefinition is not null)
                {
                    descriptors.Add(new DataLocalizedString(context, contentTypeDefinition.DisplayName, string.Empty));
                }
            }
        }

        return descriptors;
    }
}
