using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Markdown.Models;
using OrchardCore.Media;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.Markdown.Media;

internal sealed class MarkdownBodyPartPasteImageSettingsDriver : ContentTypePartDefinitionDisplayDriver<MarkdownBodyPart>
{
    internal readonly IStringLocalizer S;

    public MarkdownBodyPartPasteImageSettingsDriver(IStringLocalizer<MarkdownBodyPartPasteImageSettingsDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(ContentTypePartDefinition contentTypePartDefinition, BuildEditorContext context)
    {
        return Initialize<PasteImageSettings>("MarkdownBodyPartPasteImageSettings_Edit", model =>
        {
            var settings = contentTypePartDefinition.GetSettings<PasteImageSettings>();

            model.Mode = settings.Mode;
            model.Folder = settings.Folder;
        }).Location(l => l.Zone("Editor").Card(S["Pasted images"], "40"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentTypePartDefinition contentTypePartDefinition, UpdateTypePartEditorContext context)
    {
        // The card is posted for every editor, hidden for the ones without the setting, and the definition passed here
        // still has the editor saved before this post: the settings are saved whatever the editor, when they are posted.
        var model = new PasteImageSettings();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        if (context.Updater.ModelState.ContainsKey($"{Prefix}.{nameof(model.Mode)}"))
        {
            var saved = contentTypePartDefinition.Settings.ContainsKey(nameof(PasteImageSettings))
                ? contentTypePartDefinition.GetSettings<PasteImageSettings>()
                : null;

            // The folder of an editor without the setting is hidden: it is validated only for the editors showing it.
            var editor = await GetPostedEditorAsync(contentTypePartDefinition, context);
            var validateFolder = editor is "Wysiwyg";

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

        return Edit(contentTypePartDefinition, context);
    }

    // The editor selected on the page, posted next to the settings, or the saved one when it isn't posted.
    private static async Task<string> GetPostedEditorAsync(ContentTypePartDefinition definition, UpdateTypePartEditorContext context)
    {
        var prefix = context.HtmlFieldPrefix ?? string.Empty;
        var posted = new PostedEditor();

        await context.Updater.TryUpdateModelAsync(posted, prefix, m => m.Editor);

        var key = string.IsNullOrEmpty(prefix) ? nameof(PostedEditor.Editor) : $"{prefix}.{nameof(PostedEditor.Editor)}";

        return context.Updater.ModelState.ContainsKey(key) ? posted.Editor ?? string.Empty : definition.Editor();
    }

    private sealed class PostedEditor
    {
        public string Editor { get; set; }
    }
}
