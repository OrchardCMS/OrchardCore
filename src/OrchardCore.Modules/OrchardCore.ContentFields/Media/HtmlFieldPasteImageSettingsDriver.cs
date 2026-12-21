using Microsoft.Extensions.Localization;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Media;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.ContentFields.Media;

internal sealed class HtmlFieldPasteImageSettingsDriver : ContentPartFieldDefinitionDisplayDriver<HtmlField>
{
    internal readonly IStringLocalizer S;

    public HtmlFieldPasteImageSettingsDriver(IStringLocalizer<HtmlFieldPasteImageSettingsDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(ContentPartFieldDefinition partFieldDefinition, BuildEditorContext context)
    {
        return Initialize<PasteImageSettings>("HtmlFieldPasteImageSettings_Edit", model =>
        {
            var settings = partFieldDefinition.GetSettings<PasteImageSettings>();

            model.Mode = settings.Mode;
            model.Folder = settings.Folder;
        }).Location(l => l.Zone("Editor").Card(ContentFieldsLocalizationSources.PastedImages, "40"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentPartFieldDefinition partFieldDefinition, UpdatePartFieldEditorContext context)
    {
        // The card is posted for every editor, hidden for the ones without the setting, and the definition passed here
        // still has the editor saved before this post: the settings are saved whatever the editor, when they are posted.
        var model = new PasteImageSettings();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (context.Updater.ModelState.ContainsKey($"{Prefix}.{nameof(model.Mode)}"))
        {
            var saved = partFieldDefinition.Settings.ContainsKey(nameof(PasteImageSettings))
                ? partFieldDefinition.GetSettings<PasteImageSettings>()
                : null;

            // The folder of an editor without the setting is hidden: it is validated only for the editors showing it.
            var editor = await context.GetPostedEditorAsync(partFieldDefinition);
            var validateFolder = editor is "Wysiwyg" or "Trumbowyg";

            if (PasteImageSettings.TryUpdate(model, saved, validateFolder, out var settings))
            {
                // Nothing is saved for an editor left in the Default mode.
                if (settings is not null)
                {
                    context.Builder.WithSettings(settings);
                }
            }
            else
            {
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.Folder), S["The folder is required, and can't contain '.' or '..' segments, a drive or invalid characters."]);
            }
        }

        return Edit(partFieldDefinition, context);
    }
}
