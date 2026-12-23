using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.Helpers;

internal static class ListPartDefinitionExtensions
{
    internal static ContentTypePartDefinition[] GetListParts(this ContentTypeDefinition definition)
        => definition.Parts.Where(part => part.PartDefinition.Name == nameof(ListPart)).ToArray();

    /// <summary>
    /// Gets the list part with the given name, or else the one that isn't a named part, or else the first one.
    /// </summary>
    internal static ContentTypePartDefinition GetListPart(this ContentTypeDefinition definition, string name = null)
        => GetListPart(definition.GetListParts(), name);

    /// <summary>
    /// Gets the list part to assign to an item that doesn't specify one: a list part accepting its content type, or else
    /// any list part. The one that isn't a named part comes first.
    /// </summary>
    internal static ContentTypePartDefinition GetListPartFor(this ContentTypeDefinition definition, string containedContentType)
    {
        var listParts = definition.GetListParts();

        var acceptingListParts = listParts
            .Where(part => part.GetSettings<ListPartSettings>().ContainedContentTypes?.Contains(containedContentType) == true)
            .ToArray();

        return GetListPart(acceptingListParts) ?? GetListPart(listParts);
    }

    /// <summary>
    /// Gets the name that filters the items of a list part, or <see langword="null"/> when the content type has a single one,
    /// since all the items of the container then belong to that list.
    /// </summary>
    internal static string GetFilterName(this ContentTypePartDefinition listPart)
        => listPart.ContentTypeDefinition.GetListParts().Length > 1 ? listPart.Name : null;

    private static ContentTypePartDefinition GetListPart(ContentTypePartDefinition[] listParts, string name = null)
        => listParts.FirstOrDefault(part => part.Name == name)
            ?? listParts.FirstOrDefault(part => part.Name == nameof(ListPart))
            ?? listParts.FirstOrDefault();
}
