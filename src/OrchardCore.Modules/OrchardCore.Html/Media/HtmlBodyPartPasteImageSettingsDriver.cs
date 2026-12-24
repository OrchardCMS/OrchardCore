using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Html.Models;
using OrchardCore.Media;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.Html.Media;

internal sealed class HtmlBodyPartPasteImageSettingsDriver : ContentTypePartDefinitionDisplayDriver<HtmlBodyPart>
{
    internal readonly IStringLocalizer S;

    public HtmlBodyPartPasteImageSettingsDriver(IStringLocalizer<HtmlBodyPartPasteImageSettingsDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(ContentTypePartDefinition contentTypePartDefinition, BuildEditorContext context)
    {
        return Initialize<PasteImageSettings>("HtmlBodyPartPasteImageSettings_Edit", model =>
        {
            var settings = contentTypePartDefinition.GetSettings<PasteImageSettings>();

            model.Mode = settings.Mode;
            model.Folder = settings.Folder;
        }).Location(l => l.Zone("Editor").Card(HtmlLocalizationSources.PastedImages, "40"));
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentTypePartDefinition contentTypePartDefinition, UpdateTypePartEditorContext context)
    {
        if (contentTypePartDefinition.Editor() is "Wysiwyg" or "Trumbowyg")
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

        return Edit(contentTypePartDefinition, context);
    }
}
