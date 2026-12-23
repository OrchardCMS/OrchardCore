using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Lists.Helpers;
using OrchardCore.Lists.Models;
using OrchardCore.Lists.Services;

namespace OrchardCore.Lists.Handlers;

public class ContainedPartHandler : ContentHandlerBase
{
    private readonly IServiceProvider _serviceProvider;

    internal readonly IStringLocalizer S;

    private Dictionary<string, ContentTypeDefinition> _containedContentTypes;

    public ContainedPartHandler(
        IServiceProvider serviceProvider,
        IStringLocalizer<ContainedPartHandler> localizer)
    {
        _serviceProvider = serviceProvider;
        S = localizer;
    }

    public override async Task ValidatingAsync(ValidateContentContext context)
    {
        var contentType = context.ContentItem.ContentType;

        var containedContentTypes = await GetContainedContentTypesAsync();

        if (!containedContentTypes.TryGetValue(contentType, out var definition))
        {
            return;
        }

        if (definition.IsCreatable())
        {
            // If the content type is creatable, it means it can be created outside of a list, so we don't require the ListContentItemId to be set.
            return;
        }

        if (!context.ContentItem.TryGet<ContainedPart>(out var containedPart))
        {
            return;
        }

        if (string.IsNullOrEmpty(containedPart.ListContentItemId))
        {
            if (string.IsNullOrEmpty(containedPart.ListContentType))
            {
                return;
            }

            context.Fail(S["The content item of type '{0}' must have a valid ListContentItemId as it is contained by a list.", contentType], nameof(ContainedPart.ListContentItemId));
        }
    }

    private async Task<Dictionary<string, ContentTypeDefinition>> GetContainedContentTypesAsync()
    {
        if (_containedContentTypes == null)
        {
            // Resolve from DI to avoid circular references.
            var contentDefinitionManager = _serviceProvider.GetRequiredService<IContentDefinitionManager>();
            var typeDefinitions = await contentDefinitionManager.ListTypeDefinitionsAsync();

            // Build a lookup of all type definitions by name for quick access.
            var typeDefinitionMap = typeDefinitions.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

            _containedContentTypes = new Dictionary<string, ContentTypeDefinition>(StringComparer.OrdinalIgnoreCase);

            foreach (var typeDefinition in typeDefinitions)
            {
                foreach (var listPartDefinition in typeDefinition.GetListParts())
                {
                    var settings = listPartDefinition.GetSettings<ListPartSettings>();

                    foreach (var containedContentType in settings.ContainedContentTypes ?? [])
                    {
                        if (string.IsNullOrEmpty(containedContentType))
                        {
                            continue;
                        }

                        if (typeDefinitionMap.TryGetValue(containedContentType, out var containedTypeDef))
                        {
                            _containedContentTypes.TryAdd(containedContentType, containedTypeDef);
                        }
                    }
                }
            }
        }

        return _containedContentTypes;
    }

    /// <summary>
    /// Assigns a list part to the items created without one, for instance by a recipe or the content API.
    /// </summary>
    public override async Task CreatingAsync(CreateContentContext context)
    {
        if (!context.ContentItem.TryGet<ContainedPart>(out var containedPart) ||
            string.IsNullOrEmpty(containedPart.ListContentItemId) ||
            !string.IsNullOrEmpty(containedPart.ListPartName))
        {
            return;
        }

        var containerContentType = containedPart.ListContentType;

        if (string.IsNullOrEmpty(containerContentType))
        {
            // Resolve from DI to avoid circular references.
            var contentManager = _serviceProvider.GetRequiredService<IContentManager>();

            containerContentType = (await contentManager.GetAsync(containedPart.ListContentItemId, VersionOptions.Latest))?.ContentType;

            if (string.IsNullOrEmpty(containerContentType))
            {
                return;
            }
        }

        var contentDefinitionManager = _serviceProvider.GetRequiredService<IContentDefinitionManager>();
        var definition = await contentDefinitionManager.GetTypeDefinitionAsync(containerContentType);
        var listPart = definition?.GetListPartFor(context.ContentItem.ContentType);

        // An item without a name already belongs to 'ListPart'. Don't set it, since importing an unchanged item again is only
        // skipped when it's the same as the stored one.
        if (listPart == null || listPart.Name == nameof(ListPart))
        {
            return;
        }

        containedPart.ListPartName = listPart.Name;
        containedPart.Apply();
    }

    public override async Task CloningAsync(CloneContentContext context)
    {
        if (context.CloneContentItem.TryGet<ContainedPart>(out var containedPart))
        {
            // Resolve from DI to avoid circular references.
            var contentManager = _serviceProvider.GetRequiredService<IContentManager>();

            var listContentItem = await contentManager.GetAsync(containedPart.ListContentItemId);
            if (listContentItem != null)
            {
                var contentDefinitionManager = _serviceProvider.GetRequiredService<IContentDefinitionManager>();
                var contentTypeDefinition = await contentDefinitionManager.GetTypeDefinitionAsync(listContentItem.ContentType);
                var contentTypePartDefinition = contentTypeDefinition.GetListPart(containedPart.ListPartName);
                var settings = contentTypePartDefinition.GetSettings<ListPartSettings>();
                if (settings.EnableOrdering)
                {
                    var containerService = _serviceProvider.GetRequiredService<IContainerService>();
                    var nextOrder = await containerService.GetNextOrderNumberAsync(containedPart.ListContentItemId);
                    context.CloneContentItem.Alter<ContainedPart>(x => x.Order = nextOrder);
                }
            }
        }
    }
}
