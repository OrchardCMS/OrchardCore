using System.Text.Json.Dynamic;
using System.Text.Json.Nodes;
using OrchardCore.ContentManagement.Handlers;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.Media.Fields;
using OrchardCore.Media.Services;

namespace OrchardCore.Media.Handlers;

public class AttachedMediaFieldHandler : ContentFieldHandler<MediaField>
{
    private readonly AttachedMediaFieldFileService _attachedMediaFieldFileService;

    public AttachedMediaFieldHandler(AttachedMediaFieldFileService attachedMediaFieldFileService)
    {
        _attachedMediaFieldFileService = attachedMediaFieldFileService;
    }

    public async override Task ClonedAsync(CloneContentFieldContext context, MediaField field)
    {
        if (context.ContentPartFieldDefinition.Editor() == "Attached")
        {
            var mediaFieldNodePath = (field.Content.Node as JsonNode).GetPath();

            var (updatedPaths, dropped) = await _attachedMediaFieldFileService.CopyContentItemFilesAsync(
                field.Paths,
                context.ContentItem,
                context.CloneContentItem,
                keepLibraryPaths: true);

            var mediaFieldNode = (context.CloneContentItem.Content as JsonDynamicObject).SelectNode(mediaFieldNodePath);

            // Update the paths to the new ones, without the paths of the files that the source content item doesn't own.
            mediaFieldNode[nameof(MediaField.Paths)] = JArray.FromObject(updatedPaths.Where((_, i) => !dropped[i]).ToArray());

            if (dropped.Contains(true))
            {
                // Keep the values that are stored for each path aligned with the remaining paths.
                RemoveDroppedEntries(mediaFieldNode, nameof(MediaField.MediaTexts), dropped);
                RemoveDroppedEntries(mediaFieldNode, "Anchors", dropped);
                RemoveDroppedEntries(mediaFieldNode, "AttachedFileNames", dropped);
            }
        }
    }

    private static void RemoveDroppedEntries(JsonNode mediaFieldNode, string propertyName, bool[] dropped)
    {
        if (mediaFieldNode[propertyName] is not JsonArray values)
        {
            return;
        }

        for (var i = Math.Min(values.Count, dropped.Length) - 1; i >= 0; i--)
        {
            if (dropped[i])
            {
                values.RemoveAt(i);
            }
        }
    }
}
