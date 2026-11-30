using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Mvc.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using OrchardCore.Admin;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Notify;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Features.Models;
using OrchardCore.Features.Services;
using OrchardCore.Features.ViewModels;
using OrchardCore.Modules;
using OrchardCore.Modules.Manifest;
using OrchardCore.Routing;

namespace OrchardCore.Features.Controllers;

public sealed class AdminController : Controller
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;
    private readonly IExtensionManager _extensionManager;
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly INotifier _notifier;

    internal readonly IStringLocalizer S;
    internal readonly IHtmlLocalizer H;

    public AdminController(
        IAuthorizationService authorizationService,
        IShellHost shellHost,
        ShellSettings shellSettings,
        IExtensionManager extensionManager,
        IShellFeaturesManager shellFeaturesManager,
        INotifier notifier,
        IStringLocalizer<AdminController> stringLocalizer,
        IHtmlLocalizer<AdminController> htmlLocalizer)
    {
        _authorizationService = authorizationService;
        _shellHost = shellHost;
        _shellSettings = shellSettings;
        _extensionManager = extensionManager;
        _shellFeaturesManager = shellFeaturesManager;
        _notifier = notifier;
        S = stringLocalizer;
        H = htmlLocalizer;
    }

    [Admin("Features/{tenant?}", "Features")]
    public async Task<ActionResult> Features(
        string tenant,
        [FromServices] IShapeFactory shapeFactory)
    {
        if (!await _authorizationService.AuthorizeAsync(User, FeaturesPermissions.ManageFeatures))
        {
            return Forbid();
        }

        var viewModel = new FeaturesViewModel();

        await ExecuteAsync(tenant, async (featureService, settings, isProxy) =>
        {
            // If the user provide an invalid tenant value, we'll set it to null so it's not available on the next request.
            if (isProxy)
            {
                viewModel.IsProxy = true;
                tenant = settings.Name;
                viewModel.Name = settings.Name;
            }

            viewModel.Features = await featureService.GetModuleFeaturesAsync();
        });

        viewModel.Tenant = viewModel.IsProxy ? tenant : null;

        // The categories share one layout, so the page offers it once, beside its filters, and its lists do not
        // carry a selector of their own.
        viewModel.LayoutSelector = await shapeFactory.CreateAsync(AdminListConstants.LayoutSelectorShapeType, Arguments.From(new
        {
            ListName = FeaturesAdminList.Name,
        }));

        // The page keeps one list per category, and every list follows the configured layout.
        foreach (var group in viewModel.Features.GroupBy(feature => feature.Descriptor.Category).OrderBy(group => group.Key))
        {
            var category = group.Key ?? S["Uncategorized"].Value;
            var entries = group.OrderBy(feature => feature.Descriptor.Name)
                .Select(feature => CreateEntry(viewModel, feature, category, viewModel.Tenant)).ToArray();

            viewModel.Groups.Add(new FeatureGroupViewModel
            {
                Category = category,
                List = new AdminListContext<FeatureEntry>
                {
                    Source = entries,
                    ShowLayoutSelector = false,
                },
            });
        }

        return View(viewModel);
    }

    /// <summary>
    /// Renders the details of a feature, shown beside the list when a feature is selected.
    /// </summary>
    [Admin("Features/{id}/Details/{tenant?}", "FeaturesDetails")]
    public async Task<IActionResult> Details(
        string id,
        string tenant,
        [FromServices] IDisplayManager<FeatureEntry> displayManager,
        [FromServices] IUpdateModelAccessor updateModelAccessor)
    {
        if (!await _authorizationService.AuthorizeAsync(User, FeaturesPermissions.ManageFeatures))
        {
            return Forbid();
        }

        FeatureEntry entry = null;

        await ExecuteAsync(tenant, async (featureService, settings, isProxy) =>
        {
            var viewModel = new FeaturesViewModel
            {
                IsProxy = isProxy,
                Features = await featureService.GetModuleFeaturesAsync(),
            };

            var feature = viewModel.Features.FirstOrDefault(feature => feature.Descriptor.Id == id);

            if (feature != null)
            {
                entry = CreateEntry(viewModel, feature, feature.Descriptor.Category ?? S["Uncategorized"].Value, isProxy ? settings.Name : null);
            }
        });

        if (entry == null)
        {
            return NotFound();
        }

        var shape = await displayManager.BuildDisplayAsync(entry, updateModelAccessor.ModelUpdater, OrchardCoreConstants.DisplayType.DetailAdmin);

        // A partial view renders the details without the layout, and doesn't consume the pending notifications.
        return PartialView("FeatureDetails", shape);
    }

    internal static FeatureEntry CreateEntry(FeaturesViewModel viewModel, ModuleFeature feature, string category, string tenant)
    {
        var descriptor = feature.Descriptor;
        var isAlwaysEnabled = feature.IsAlwaysEnabled;

        if (viewModel.IsProxy && descriptor.Id == FeaturesConstants.FeatureId)
        {
            isAlwaysEnabled = false;
        }

        // The features this one depends on, whether it declares them itself or reaches them through a dependency.
        var dependencies = feature.FeatureDependencies
            .Select(dependency => viewModel.Features.FirstOrDefault(f => f.Descriptor.Id == dependency.Id))
            .Where(f => f != null)
            .OrderBy(f => f.Descriptor.Name)
            .Select(f => f.Descriptor)
            .ToList();

        var missingDependencies = feature.FeatureDependencies
            .Where(dependency => !viewModel.Features.Any(f => f.Descriptor.Id == dependency.Id))
            .ToList();

        // The links are declared by the manifest of the feature, or of its module for all of its features.
        var moduleInfo = descriptor.Extension?.Manifest?.ModuleInfo;
        var featureInfo = moduleInfo?.Features.FirstOrDefault(f => f.Id == descriptor.Id);

        return new FeatureEntry
        {
            Feature = feature,
            Tenant = tenant,
            IsAlwaysEnabled = isAlwaysEnabled,
            CanDisable = !descriptor.EnabledByDependencyOnly && !isAlwaysEnabled && category != "Core" && descriptor.Name != Application.ModuleName,
            CanEnable = !descriptor.EnabledByDependencyOnly && missingDependencies.Count == 0 && descriptor.Id != "OrchardCore.Setup" && descriptor.Id != "OrchardCore.AutoSetup",
            DirectDependencies = dependencies.Where(dependency => descriptor.Dependencies.Contains(dependency.Id)).ToList(),
            IndirectDependencies = dependencies.Where(dependency => !descriptor.Dependencies.Contains(dependency.Id)).ToList(),
            MissingDependencies = missingDependencies.ToList(),
            EnabledDependents = (feature.EnabledDependentFeatures ?? []).OrderBy(f => f.Name).ToList(),
            DocumentationUrl = GetLink(featureInfo?.DocumentationUrl, moduleInfo?.DocumentationUrl),
            Videos = GetVideos(moduleInfo, descriptor.Id),
        };
    }

    [HttpPost]
    [ActionName(nameof(Features))]
    [FormValueRequired("submit.Save")]
    public async Task<ActionResult> Save(SaveFeaturesViewModel model, string tenant)
    {
        if (!await _authorizationService.AuthorizeAsync(User, FeaturesPermissions.ManageFeatures))
        {
            return Forbid();
        }

        var enableIds = model.EnableIds ?? [];
        var disableIds = model.DisableIds ?? [];

        await ExecuteAsync(tenant, async (featureService, settings, isProxy) =>
        {
            var viewModel = new FeaturesViewModel
            {
                IsProxy = isProxy,
                Features = await featureService.GetModuleFeaturesAsync(),
            };

            // Only the switches that could be turned are applied, and only when the feature is not already in the
            // requested state, e.g. when the page was loaded before another change.
            var entries = viewModel.Features
                .Where(feature => enableIds.Contains(feature.Descriptor.Id) || disableIds.Contains(feature.Descriptor.Id))
                .Select(feature => CreateEntry(viewModel, feature, feature.Descriptor.Category ?? S["Uncategorized"].Value, null))
                .ToArray();

            var featuresToDisable = entries
                .Where(entry => entry.CanDisable && entry.Feature.IsEnabled && disableIds.Contains(entry.Feature.Descriptor.Id))
                .Select(entry => entry.Feature.Descriptor)
                .ToArray();

            var featuresToEnable = entries
                .Where(entry => entry.CanEnable && !entry.Feature.IsEnabled && enableIds.Contains(entry.Feature.Descriptor.Id))
                .Select(entry => entry.Feature.Descriptor)
                .ToArray();

            if (featuresToDisable.Length == 0 && featuresToEnable.Length == 0)
            {
                await _notifier.InformationAsync(H["There were no changes to save."]);

                return;
            }

            var (disabled, enabled) = await featureService.UpdateFeaturesAsync(featuresToDisable, featuresToEnable);

            // The features enabled on demand follow the others, and are not worth a mention.
            var disabledFeatures = disabled.Where(feature => !feature.EnabledByDependencyOnly).ToArray();
            var enabledFeatures = enabled.Where(feature => !feature.EnabledByDependencyOnly).ToArray();

            await NotifyAsync(enabledFeatures.Where(feature => !disabledFeatures.Contains(feature)).ToArray(), true);
            await NotifyAsync(disabledFeatures.Where(feature => !enabledFeatures.Contains(feature)).ToArray(), false);
        });

        if (!string.IsNullOrWhiteSpace(tenant) &&
            _shellHost.TryGetSettings(tenant, out var settings) &&
            settings.Name != _shellSettings.Name)
        {
            return RedirectToAction(nameof(Features), new { tenant });
        }

        return RedirectToAction(nameof(Features), new { tenant = (string)null });
    }

    private static List<FeatureVideo> GetVideos(ModuleAttribute moduleInfo, string featureId)
    {
        if (moduleInfo == null)
        {
            return [];
        }

        var videos = new List<FeatureVideo>();

        foreach (var video in moduleInfo.Videos)
        {
            if (video.FeatureId != featureId || string.IsNullOrWhiteSpace(video.Title) || GetLink(video.Url) is not { } url)
            {
                continue;
            }

            var (player, playerUrl) = GetPlayer(new Uri(url));

            videos.Add(new FeatureVideo
            {
                Title = video.Title,
                Url = url,
                Player = player,
                PlayerUrl = playerUrl,
            });
        }

        return videos;
    }

    private static readonly string[] _videoFileExtensions = [".mp4", ".webm", ".ogg", ".ogv"];

    // How the admin plays a video, and from where: the player of YouTube in privacy-enhanced mode, which sets no cookie
    // until the video is played, the player of Vimeo, which doesn't track the viewer, or the file itself.
    internal static (FeatureVideoPlayer Player, string Url) GetPlayer(Uri uri)
    {
        var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
        var path = uri.AbsolutePath;

        if (host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
        {
            return Embed("https://www.youtube-nocookie.com/embed/", path.Trim('/'));
        }

        if (host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase) ||
            host.Equals("m.youtube.com", StringComparison.OrdinalIgnoreCase) ||
            host.Equals("youtube-nocookie.com", StringComparison.OrdinalIgnoreCase))
        {
            if (path.Equals("/watch", StringComparison.OrdinalIgnoreCase))
            {
                return Embed("https://www.youtube-nocookie.com/embed/", QueryHelpers.ParseQuery(uri.Query).TryGetValue("v", out var id) ? id.ToString() : null);
            }

            if (path.StartsWith("/embed/", StringComparison.OrdinalIgnoreCase))
            {
                return Embed("https://www.youtube-nocookie.com/embed/", path["/embed/".Length..].Trim('/'));
            }

            return (FeatureVideoPlayer.None, null);
        }

        if (host.Equals("vimeo.com", StringComparison.OrdinalIgnoreCase))
        {
            return Embed("https://player.vimeo.com/video/", path.Trim('/'), "?dnt=1", digitsOnly: true);
        }

        if (host.Equals("player.vimeo.com", StringComparison.OrdinalIgnoreCase) && path.StartsWith("/video/", StringComparison.OrdinalIgnoreCase))
        {
            return Embed("https://player.vimeo.com/video/", path["/video/".Length..].Trim('/'), "?dnt=1", digitsOnly: true);
        }

        if (_videoFileExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)))
        {
            return (FeatureVideoPlayer.File, uri.AbsoluteUri);
        }

        return (FeatureVideoPlayer.None, null);

        static (FeatureVideoPlayer, string) Embed(string player, string id, string query = "", bool digitsOnly = false)
        {
            // A video id is made of letters, digits, dashes and underscores, only of digits for Vimeo.
            if (string.IsNullOrEmpty(id) || !id.All(c => digitsOnly ? char.IsAsciiDigit(c) : char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            {
                return (FeatureVideoPlayer.None, null);
            }

            return (FeatureVideoPlayer.Embed, player + id + query);
        }
    }

    private static string GetLink(params string[] urls)
    {
        // Only absolute links to a web page are rendered, so a manifest can't run a script from the admin.
        foreach (var url in urls)
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            {
                return uri.AbsoluteUri;
            }
        }

        return null;
    }

    private async Task ExecuteAsync(string tenant, Func<FeatureService, ShellSettings, bool, Task> action)
    {
        if (_shellSettings.IsDefaultShell() &&
            !string.IsNullOrWhiteSpace(tenant) &&
            _shellHost.TryGetSettings(tenant, out var settings) &&
            !settings.IsDefaultShell() &&
            settings.IsRunning())
        {
            // At this point, we know that this request is being executed from the Default tenant.
            // Also, we were able to find a matching and running tenant that isn't the Default one.
            // Therefore, it is safe to create a scope for the given tenant.
            var shellScope = await _shellHost.GetScopeAsync(settings);

            await shellScope.UsingAsync(async scope =>
            {
                var shellFeatureManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
                var extensionManager = scope.ServiceProvider.GetRequiredService<IExtensionManager>();

                // At this point we apply the action on the given tenant.
                await action(new FeatureService(shellFeatureManager, extensionManager), scope.ShellContext.Settings, true);
            });

            return;
        }

        // At this point we apply the action on the current tenant.
        await action(new FeatureService(_shellFeaturesManager, _extensionManager), _shellSettings, false);
    }

    private async ValueTask NotifyAsync(IFeatureInfo[] features, bool enabled)
    {
        if (features.Length == 0)
        {
            return;
        }

        if (enabled)
        {
            await _notifier.SuccessAsync(H.Plural(features.Length, "The feature {1} was enabled.", "The following features were enabled: {1}.", string.Join(", ", features.Select(f => f.Name ?? f.Id))));
        }
        else
        {
            await _notifier.SuccessAsync(H.Plural(features.Length, "The feature {1} was disabled.", "The following features were disabled: {1}.", string.Join(", ", features.Select(f => f.Name ?? f.Id))));
        }
    }
}
