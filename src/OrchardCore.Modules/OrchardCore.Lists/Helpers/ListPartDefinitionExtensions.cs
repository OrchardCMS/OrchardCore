using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Lists.Models;

namespace OrchardCore.Lists.Helpers;

internal static class ListPartDefinitionExtensions
{
    internal static ContentTypePartDefinition[] GetListParts(this ContentTypeDefinition definition)
        => definition.Parts.Where(part => part.PartDefinition.Name == nameof(ListPart)).ToArray();

    /// <summary>
    /// Gets the list part with the given name, or the default one when there is no such part. The default list part is the
    /// one that isn't named, or else the first one. It owns the contained items that don't specify a list part.
    /// </summary>
    internal static ContentTypePartDefinition GetListPart(this ContentTypeDefinition definition, string name = null)
    {
        var listParts = definition.GetListParts();

        return listParts.FirstOrDefault(part => part.Name == name)
            ?? listParts.FirstOrDefault(part => part.Name == nameof(ListPart))
            ?? listParts.FirstOrDefault();
    }

    /// <summary>
    /// Restricts the options to the items of a list part. A content type with a single list part doesn't need it, since
    /// all the items of the container belong to that list.
    /// </summary>
    internal static ContainedItemOptions ForListPart(this ContainedItemOptions options, ContentTypePartDefinition listPart)
    {
        var definition = listPart.ContentTypeDefinition;

        if (definition.GetListParts().Length > 1)
        {
            options.ListPartName = listPart.Name;
            options.IsDefaultListPart = definition.GetListPart().Name == listPart.Name;
        }

        return options;
    }
}
