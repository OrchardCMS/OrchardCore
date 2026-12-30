using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Media.Fields;
using OrchardCore.Media.Services;
using OrchardCore.Media.Settings;
using OrchardCore.Media.ViewModels;
using OrchardCore.Mvc.ModelBinding;

namespace OrchardCore.Media.Drivers;

public sealed class MediaFieldDisplayDriver : ContentFieldDisplayDriver<MediaField>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    private AttachedMediaFieldFileService _attachedMediaFieldFileService;

    internal readonly IStringLocalizer S;

    public MediaFieldDisplayDriver(
        IServiceProvider serviceProvider,
        IStringLocalizer<MediaFieldDisplayDriver> localizer,
        ILogger<MediaFieldDisplayDriver> logger)
    {
        _serviceProvider = serviceProvider;
        S = localizer;
        _logger = logger;
    }

    // Resolved on demand as it is only used by the editor, while the driver is built for every displayed media field.
    private AttachedMediaFieldFileService AttachedMediaFieldFileService
        => _attachedMediaFieldFileService ??= _serviceProvider.GetRequiredService<AttachedMediaFieldFileService>();

    public override IDisplayResult Display(MediaField field, BuildFieldDisplayContext context)
    {
        return Initialize<DisplayMediaFieldViewModel>(GetDisplayShapeType(context), model =>
        {
            model.Field = field;
            model.Part = context.ContentPart;
            model.PartFieldDefinition = context.PartFieldDefinition;
        })
        .Location(OrchardCoreConstants.DisplayType.Detail, "Content")
        .Location(OrchardCoreConstants.DisplayType.Summary, "Content");
    }

    public override IDisplayResult Edit(MediaField field, BuildFieldEditorContext context)
    {
        var itemPaths = field.Paths?.ToList().Select(p => new EditMediaFieldItemInfo { Path = p }).ToArray() ?? [];

        return Initialize<EditMediaFieldViewModel>(GetEditorShapeType(context), model =>
        {
            var settings = context.PartFieldDefinition.GetSettings<MediaFieldSettings>();

            for (var i = 0; i < itemPaths.Length; i++)
            {
                if (settings.AllowMediaText && i < field.MediaTexts?.Length)
                {
                    itemPaths[i].MediaText = field.MediaTexts[i];
                }

                if (settings.AllowAnchors)
                {
                    var anchors = field.GetAnchors();
                    if (anchors != null && i < anchors.Length)
                    {
                        itemPaths[i].Anchor = anchors[i];
                    }
                }

                var filenames = field.GetAttachedFileNames();
                if (filenames != null && i < filenames.Length)
                {
                    itemPaths[i].AttachedFileName = filenames[i];
                }
            }

            model.Paths = JConvert.SerializeObject(itemPaths, JOptions.CamelCase);
            model.TempUploadFolder = AttachedMediaFieldFileService.GetMediaFieldsTempSubFolder();
            model.Field = field;
            model.Part = context.ContentPart;
            model.PartFieldDefinition = context.PartFieldDefinition;
            model.AllowMediaText = settings.AllowMediaText;
            model.AllowedExtensions = settings.AllowedExtensions ?? [];
        }).Processing<EditMediaFieldViewModel>(async model =>
        {
            // The editor is rendered after an update when the content item wasn't saved. The next submission may be for another content
            // item, so the files uploaded with this one are restored in the temporary folder of the user.
            var hasUploads = false;
            var isValid = context.Updater?.ModelState?.IsValid ?? true;

            foreach (var item in itemPaths)
            {
                var uploadPath = await AttachedMediaFieldFileService.RestoreUploadAsync(item.Path, isValid);

                if (uploadPath is not null)
                {
                    item.Path = uploadPath;
                    hasUploads = true;
                }
            }

            if (hasUploads)
            {
                model.Paths = JConvert.SerializeObject(itemPaths, JOptions.CamelCase);
            }
        });
    }

    public override async Task<IDisplayResult> UpdateAsync(MediaField field, UpdateFieldEditorContext context)
    {
        var model = new EditMediaFieldViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix, f => f.Paths);

        // Deserializing an empty string doesn't return an array
        var items = string.IsNullOrWhiteSpace(model.Paths)
            ? []
            : JConvert.DeserializeObject<List<EditMediaFieldItemInfo>>(model.Paths, JOptions.CamelCase);

        // If it's an attached media field editor the files are automatically handled by _attachedMediaFieldFileService.
        if (string.Equals(context.PartFieldDefinition.Editor(), "Attached", StringComparison.OrdinalIgnoreCase))
        {
            var modelState = context.Updater.ModelState;

            // Whether the form is valid is only known at the end of the request, once all the drivers have run.
            ShellScope.RegisterBeforeDispose(_ => modelState.IsValid
                ? Task.CompletedTask
                : AttachedMediaFieldFileService.RestoreUploadsAsync());

            try
            {
                await AttachedMediaFieldFileService.HandleFilesOnFieldUpdateAsync(items, context.ContentPart.ContentItem, storedPaths: field.Paths);
            }
            catch (AggregateException e)
            {
                e.Handle((x) =>
                {
                    if (x is FileNotFoundException ex)
                    {
                        // If the file is not found: add a model error specific for the field.
                        context.Updater.ModelState.AddModelError(
                            Prefix,
                            nameof(model.Paths),
                            S["{0}: The file {1} was not found. Reupload the file.", context.PartFieldDefinition.DisplayName(), ex.FileName]);
                        _logger.LogError(
                            e,
                            "{FileName} - {Message}, while handling attached media files for field '{Field}'",
                            ex.FileName,
                            ex.Message,
                            context.PartFieldDefinition.DisplayName());

                        return true;
                    }

                    return false;
                });
            }
            catch (Exception e)
            {
                // Log the error and add a generic error message.
                context.Updater.ModelState.AddModelError(Prefix, nameof(model.Paths), S["{0}: There was an error handling the files.", context.PartFieldDefinition.DisplayName()]);
                _logger.LogError(e, "Error handling attached media files for field '{Field}'", context.PartFieldDefinition.DisplayName());
            }

            // Set after the files are handled, as the items with a rejected path are removed.
            field.SetAttachedFileNames(items.Where(i => !i.IsRemoved).Select(i => i.AttachedFileName).ToArray());
        }

        field.Paths = items.Where(p => !p.IsRemoved).Select(p => p.Path).ToArray();

        var settings = context.PartFieldDefinition.GetSettings<MediaFieldSettings>();

        if (settings.AllowedExtensions?.Length > 0)
        {
            for (var i = 0; i < field.Paths.Length; i++)
            {
                var extension = Path.GetExtension(field.Paths[i]);

                if (!settings.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    context.Updater.ModelState.AddModelError(Prefix, nameof(model.Paths), S["Media extension is not allowed. Only media with '{0}' extensions are allowed.", string.Join(", ", settings.AllowedExtensions)]);
                }
            }
        }

        if (settings.Required && field.Paths.Length < 1)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.Paths), S["A value is required for {0}.", context.PartFieldDefinition.DisplayName()]);
        }

        if (field.Paths.Length > 1 && !settings.Multiple)
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.Paths), S["{0}: Selecting multiple media is forbidden.", context.PartFieldDefinition.DisplayName()]);
        }

        if (settings.AllowMediaText)
        {
            field.MediaTexts = items.Select(t => t.MediaText).ToArray();
        }
        else
        {
            field.MediaTexts = [];
        }

        if (settings.AllowAnchors)
        {
            field.SetAnchors(items.Select(t => t.Anchor).ToArray());
        }
        else if (field.Content.ContainsKey("Anchors")) // Less well known properties should be self healing.
        {
            field.Content.Remove("Anchors");
        }

        return Edit(field, context);
    }
}
