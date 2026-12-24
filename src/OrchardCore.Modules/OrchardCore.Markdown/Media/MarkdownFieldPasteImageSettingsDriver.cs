using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Markdown.Fields;
using OrchardCore.Media;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.Markdown.Media;

internal sealed class MarkdownFieldPasteImageSettingsDriver : ContentPartFieldDefinitionDisplayDriver<MarkdownField>
{
    internal readonly IStringLocalizer S;

    public MarkdownFieldPasteImageSettingsDriver(IStringLocalizer<MarkdownFieldPasteImageSettingsDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(ContentPartFieldDefinition partFieldDefinition, BuildEditorContext context)
    {
        return Initialize<PasteImageSettings>("MarkdownFieldPasteImageSettings_Edit", model =>
        {
            var settings = partFieldDefinition.GetSettings<PasteImageSettings>();

            model.Mode = settings.Mode;
            model.Folder = settings.Folder;
        }).Location(l => l.Zone("Editor").Card(MarkdownLocalizationSources.PastedImages, "40"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentPartFieldDefinition partFieldDefinition, UpdatePartFieldEditorContext context)
    {
        if (partFieldDefinition.Editor() == "Wysiwyg")
        {
            var model = new PasteImageSettings();

            await context.Updater.TryUpdateModelAsync(model, Prefix);

            // The folder is only required to upload the images.
            if (PasteImageSettings.TryNormalizeFolder(model.Folder, out var folder) || model.Mode != PasteImageMode.Media)
            {
                context.Builder.WithSettings(new PasteImageSettings
                {
                    Mode = model.Mode,
                    Folder = folder ?? PasteImageSettings.DefaultFolder,
                });
            }
            else
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.Folder), S["The folder is required, and can't contain '.' or '..' segments, a drive or invalid characters."]);
            }
        }

        return Edit(partFieldDefinition, context);
    }
}
