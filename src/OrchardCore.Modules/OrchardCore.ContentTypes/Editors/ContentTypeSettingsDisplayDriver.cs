using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;

namespace OrchardCore.ContentTypes.Editors;

public sealed class ContentTypeSettingsDisplayDriver : ContentTypeDefinitionDisplayDriver
{
    private static readonly ContentTypeDefinitionDriverOptions s_defaultOptions = new();
    private readonly IStereotypeService _stereotypeService;
    private readonly IContentDefinitionManager _contentDefinitionManager;
    private readonly ContentTypeDefinitionOptions _options;

    internal readonly IStringLocalizer S;

    public ContentTypeSettingsDisplayDriver(
        IStringLocalizer<ContentTypeSettingsDisplayDriver> stringLocalizer,
        IOptions<ContentTypeDefinitionOptions> options,
        IStereotypeService stereotypeService,
        IContentDefinitionManager contentDefinitionManager)
    {
        S = stringLocalizer;
        _options = options.Value;
        _stereotypeService = stereotypeService;
        _contentDefinitionManager = contentDefinitionManager;
    }

    public override async Task<IDisplayResult> EditAsync(ContentTypeDefinition contentTypeDefinition, BuildEditorContext context)
    {
        var settings = contentTypeDefinition.GetSettings<ContentTypeSettings>();
        var options = await GetOptionsAsync(contentTypeDefinition, settings.Stereotype);

        var results = new List<IDisplayResult>
        {
            Initialize<ContentTypeSettingsViewModel>("ContentTypeSettings_Edit", model => PopulateViewModel(model, settings, options))
                .Location(l => l.Zone("Content", "5").Card(CommonLocalizationSources.General, "10")),
        };

        // The behavior card is only rendered when at least one of its options can be changed.
        if (options.ShowCreatable || options.ShowListable || options.ShowDraftable || options.ShowVersionable || options.ShowSecurable)
        {
            results.Add(Initialize<ContentTypeSettingsViewModel>("ContentTypeSettingsBehavior_Edit", model => PopulateViewModel(model, settings, options))
                .Location(l => l.Zone("Content", "5").Card(ContentTypesLocalizationSources.Behavior, "15")));
        }

        return Combine(results);
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentTypeDefinition contentTypeDefinition, UpdateTypeEditorContext context)
    {
        var model = new ContentTypeSettingsViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix);

        var stereotype = model.Stereotype?.Trim();
        context.Builder.WithDescription(model.Description);
        context.Builder.Stereotype(stereotype);
        context.Builder.WithCategory(model.Category);
        context.Builder.WithThumbnailPath(model.ThumbnailPath);

        if (!IsAlphaNumericOrEmpty(stereotype))
        {
            context.Updater.ModelState.AddModelError(nameof(ContentTypeSettingsViewModel.Stereotype), S["The stereotype should be alphanumeric."]);
        }

        // Apply the settings the editor showed, which depend on the stereotype the type had when the editor was built.
        // The options of the posted stereotype would ignore the settings cleared in the same save.
        var options = await GetOptionsAsync(contentTypeDefinition, contentTypeDefinition.GetSettings<ContentTypeSettings>().Stereotype);

        Apply(context, model, options);

        return await EditAsync(contentTypeDefinition, context);
    }

    private static void PopulateViewModel(ContentTypeSettingsViewModel model, ContentTypeSettings settings, ContentTypeDefinitionDriverOptions options)
    {
        model.Creatable = settings.Creatable;
        model.Listable = settings.Listable;
        model.Draftable = settings.Draftable;
        model.Versionable = settings.Versionable;
        model.Securable = settings.Securable;
        model.Stereotype = settings.Stereotype;
        model.Description = settings.Description;
        model.Category = settings.Category;
        model.ThumbnailPath = settings.ThumbnailPath;
        model.Options = options;
    }

    private static void Apply(UpdateTypeEditorContext context, ContentTypeSettingsViewModel model, ContentTypeDefinitionDriverOptions options)
    {
        if (options.ShowVersionable)
        {
            if (model.Versionable)
            {
                context.Builder.Versionable();
            }
            else
            {
                context.Builder.NotVersionable();
            }
        }

        if (options.ShowCreatable)
        {
            if (model.Creatable)
            {
                context.Builder.Creatable();
            }
            else
            {
                context.Builder.NotCreatable();
            }
        }

        if (options.ShowSecurable)
        {
            if (model.Securable)
            {
                context.Builder.Securable();
            }
            else
            {
                context.Builder.NotSecurable();
            }
        }

        if (options.ShowListable)
        {
            if (model.Listable)
            {
                context.Builder.Listable();
            }
            else
            {
                context.Builder.NotListable();
            }
        }

        if (options.ShowDraftable)
        {
            if (model.Draftable)
            {
                context.Builder.Draftable();
            }
            else
            {
                context.Builder.NotDraftable();
            }
        }
    }

    private async Task<ContentTypeDefinitionDriverOptions> GetOptionsAsync(ContentTypeDefinition contentTypeDefinition, string stereotype)
    {
        var options = s_defaultOptions;

        if (contentTypeDefinition.Name != null
            && _options.ContentTypes.TryGetValue(contentTypeDefinition.Name, out var typeOptions))
        {
            options = typeOptions;
        }

        if (stereotype != null
            && _options.Stereotypes.TryGetValue(stereotype, out var stereotypesOptions))
        {
            options = stereotypesOptions;
        }

        options.Stereotypes = await _stereotypeService.GetStereotypesAsync();

        options.Categories = (await _contentDefinitionManager.ListTypeDefinitionsAsync())
            .Select(t => t.GetSettings<ContentTypeSettings>()?.Category)
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c);

        return options;
    }

    private static bool IsAlphaNumericOrEmpty(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return true;
        }

        var startWithLetter = char.IsLetter(value[0]);

        return value.Length == 1
            ? startWithLetter
            : startWithLetter && value.Skip(1).All(c => char.IsLetterOrDigit(c));
    }
}
