using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using OrchardCore.Admin;
using OrchardCore.DataLocalization.Services;
using OrchardCore.DataLocalization.ViewModels;
using OrchardCore.Localization;
using OrchardCore.Localization.Data;
using OrchardCore.Modules;

namespace OrchardCore.DataLocalization.Controllers;

[Admin("Localization/UI/{action}", "UITranslations{action}")]
[Feature("OrchardCore.DataLocalization.UI")]
public sealed class UITranslationsController : Controller
{
    private const string EditorView = "~/Areas/OrchardCore.DataLocalization/Views/Admin/Index.cshtml";

    private readonly IAuthorizationService _authorization;
    private readonly ILocalizationService _localization;
    private readonly IUITranslationsManager _manager;
    private readonly IStringLocalizerFactory _localizerFactory;
    private readonly IStringLocalizer S;

    public UITranslationsController(
        IAuthorizationService authorization,
        ILocalizationService localization,
        IUITranslationsManager manager,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<UITranslationsController> localizer)
    {
        _authorization = authorization;
        _localization = localization;
        _manager = manager;
        _localizerFactory = localizerFactory;
        S = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string translationCulture, string search)
    {
        var culture = translationCulture;
        var cultures = await GetAllowedCulturesAsync();
        if (cultures.Length == 0)
        {
            return Forbid();
        }

        if (culture != null && !cultures.Contains(culture, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(S["Select an authorized configured culture."].Value);
        }

        return View(EditorView, await BuildModelAsync(cultures, culture, search));
    }

    [HttpGet]
    public async Task<IActionResult> GetStrings(string translationCulture)
    {
        var culture = translationCulture;
        var cultures = await GetAllowedCulturesAsync();
        if (!cultures.Contains(culture, StringComparer.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        var model = await BuildModelAsync(cultures, culture);
        return Ok(new { culture = model.CurrentCulture, providers = model.Providers, pluralForms = model.PluralForms });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromBody] UITranslationUpdateModel model)
    {
        if (model == null || string.IsNullOrEmpty(model.Culture) || model.Translations == null || !ModelState.IsValid)
        {
            return BadRequest(new { message = S["Invalid translation request."].Value });
        }

        if (!await CanEditAsync(model.Culture))
        {
            return Forbid();
        }

        try
        {
            await _manager.UpdateAsync(model.Culture, model.Translations);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            return BadRequest(new { message = S["Invalid translation: {0}", exception.Message].Value });
        }

        return Ok(new { success = true, message = S["Translations saved successfully."].Value });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public async Task<IActionResult> Import(string translationCulture, IFormFile file)
    {
        var culture = translationCulture;
        if (!await CanEditAsync(culture))
        {
            return Forbid();
        }

        if (file == null || file.Length == 0 || file.Length > 2 * 1024 * 1024)
        {
            return BadRequest(new { message = S["Select a PO file no larger than 2 MB."].Value });
        }

        try
        {
            using var reader = new StreamReader(file.OpenReadStream(), new UTF8Encoding(false, true));
            await _manager.ImportAsync(culture, Path.GetExtension(file.FileName).TrimStart('.'), reader);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            return BadRequest(new { message = S["Invalid PO import: {0}", exception.Message].Value });
        }

        return Ok(new { success = true, message = S["Translations imported successfully."].Value });
    }

    [HttpGet]
    public async Task<IActionResult> Export(string translationCulture, string format = "po")
    {
        var culture = translationCulture;
        if (!(await GetAllowedCulturesAsync()).Contains(culture, StringComparer.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        try
        {
            await _manager.ExportAsync(culture, format, writer);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(exception.Message);
        }

        return File(Encoding.UTF8.GetBytes(writer.ToString()), "text/plain; charset=utf-8", $"{culture}.overrides.{format}");
    }

    private async Task<TranslationEditorViewModel> BuildModelAsync(string[] cultures, string culture, string search = null)
    {
        culture = cultures.FirstOrDefault(value => string.Equals(value, culture, StringComparison.OrdinalIgnoreCase)) ?? cultures.FirstOrDefault();
        var overrides = culture == null ? [] : await _manager.GetTranslationsAsync(culture);
        var translatedValues = overrides.ToDictionary(translation => (translation.Context, translation.Key), translation => translation.Values);
        var allowedCultures = new List<CultureViewModel>();
        foreach (var name in cultures)
        {
            allowedCultures.Add(new CultureViewModel
            {
                Name = name,
                DisplayName = CultureInfo.GetCultureInfo(name).DisplayName,
                CanEdit = await CanEditAsync(name),
            });
        }

        var pluralForms = culture == null ? [] : _manager.GetPluralRule(culture).Forms;
        var fallbacks = culture == null ? new Dictionary<(string, string), string[]>() : _manager.GetFallbackTranslations(culture);
        // A context/key can be extracted by several assemblies; edit it once and retain all metadata.
        var resources = _manager.GetResources().GroupBy(resource => (resource.Context, resource.Key)).Select(group => new
        {
            Resource = group.First(),
            Metadata = group.SelectMany(resource => resource.Metadata).Distinct().ToArray(),
        });
        return new TranslationEditorViewModel
        {
            IsUILocalization = true,
            CurrentCulture = culture,
            AllowedCultures = allowedCultures,
            IsReadOnly = !allowedCultures.Any(value => value.Name == culture && value.CanEdit),
            PluralForms = pluralForms.Select(form => new PluralFormViewModel
            {
                Description = form.GetDescription(_localizerFactory),
                Examples = form.Examples,
            }).ToList(),
            Search = search,
            Providers = resources.GroupBy(item => item.Resource.AssemblyName).Select(assembly => new TranslatableStringGroupViewModel
            {
                Name = assembly.Key,
                SubGroups = assembly.GroupBy(item => item.Resource.Context).Select(context => new TranslatableStringSubGroupViewModel
                {
                    Name = context.Key,
                    Strings = context.Select(item => new TranslatableStringViewModel
                    {
                        Context = item.Resource.Context,
                        Key = item.Resource.Key,
                        Plural = item.Resource.Plural,
                        Metadata = item.Metadata,
                        FormatArguments = item.Metadata
                            .Where(metadata => metadata.StartsWith("#. Format arguments: ", StringComparison.Ordinal))
                            .Select(metadata => metadata["#. Format arguments: ".Length..]).ToArray(),
                        // Stored plural values can have fewer forms than the culture rule, e.g. after it gained a form.
                        Values = Enumerable.Range(0, item.Resource.Plural == null ? 1 : pluralForms.Count)
                            .Select(form => translatedValues.TryGetValue((item.Resource.Context, item.Resource.Key), out var values)
                                ? values.ElementAtOrDefault(form) ?? string.Empty : string.Empty).ToArray(),
                        Fallback = fallbacks.GetValueOrDefault((item.Resource.Context, item.Resource.Key)),
                    }).ToList(),
                }).ToList(),
            }).ToList(),
        };
    }

    private async Task<string[]> GetAllowedCulturesAsync()
    {
        var cultures = await _localization.GetSupportedCulturesAsync();
        if (await _authorization.AuthorizeAsync(User, DataLocalizationPermissions.ViewDynamicTranslations))
        {
            return cultures;
        }

        var allowed = new List<string>();
        foreach (var culture in cultures)
        {
            if (await CanEditAsync(culture))
            {
                allowed.Add(culture);
            }
        }

        return allowed.ToArray();
    }

    private async Task<bool> CanEditAsync(string culture)
    {
        culture = (await _localization.GetSupportedCulturesAsync())
            .FirstOrDefault(value => string.Equals(value, culture, StringComparison.OrdinalIgnoreCase));
        return culture != null &&
            (await _authorization.AuthorizeAsync(User, DataLocalizationPermissions.ManageTranslations) ||
             await _authorization.AuthorizeAsync(User, DataLocalizationPermissions.CreateCulturePermission(culture, CultureInfo.GetCultureInfo(culture).DisplayName)));
    }
}
