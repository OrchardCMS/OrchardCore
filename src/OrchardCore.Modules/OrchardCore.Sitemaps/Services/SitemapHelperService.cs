using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.Modules.Services;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.Sitemaps.Models;

namespace OrchardCore.Sitemaps.Services;

public class SitemapHelperService : ISitemapHelperService
{
    // Path requirements for sitemaps include . as acceptable character.
    public static readonly char[] InvalidCharactersForPath = ":?#[]@!$&'()*+,;=<>\\|%".ToCharArray();
    // Path separators and characters that are not valid in a file name on any platform.
    public static readonly char[] InvalidCharactersForName = "/\\:*?\"<>|".ToCharArray();
    public const int MaxPathLength = 1024;
    public const string Prefix = "";
    public const string Path = "Path";

    private readonly ISlugService _slugService;
    private readonly ISitemapManager _sitemapManager;
    protected readonly IStringLocalizer S;

    public SitemapHelperService(
        ISlugService slugService,
        ISitemapManager sitemapManager,
        IStringLocalizer<SitemapHelperService> stringLocalizer
        )
    {
        _slugService = slugService;
        _sitemapManager = sitemapManager;
        S = stringLocalizer;
    }

    public async Task ValidatePathAsync(string path, IUpdateModel updater, string sitemapId = null)
    {
        // Keep localized text as similar to Autoroute as possible.
        if (path == "/")
        {
            updater.ModelState.AddModelError(Prefix, Path, S["Your permalink can't be set to the homepage"]);
        }

        if (path.IndexOfAny(InvalidCharactersForPath) > -1 || path.IndexOf(' ') > -1)
        {
            var invalidCharactersForMessage = string.Join(", ", InvalidCharactersForPath.Select(c => $"\"{c}\""));
            updater.ModelState.AddModelError(Prefix, Path, S["Please do not use any of the following characters in your permalink: {0}. No spaces are allowed (please use dashes or underscores instead).", invalidCharactersForMessage]);
        }

        // Precludes possibility of collision with Autoroute as Autoroute excludes . as a valid path character.
        if (!path.EndsWith(Sitemap.PathExtension))
        {
            updater.ModelState.AddModelError(Prefix, Path, S["Your permalink must end with {0}.", Sitemap.PathExtension]);
        }

        if (path.Length > MaxPathLength)
        {
            updater.ModelState.AddModelError(Prefix, Path, S["Your permalink is too long. The permalink can only be up to {0} characters.", MaxPathLength]);
        }

        var routeExists = false;
        if (string.IsNullOrEmpty(sitemapId))
        {
            routeExists = (await _sitemapManager.GetSitemapsAsync())
                .Any(p => string.Equals(p.Path, path.TrimStart('/'), StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            routeExists = (await _sitemapManager.GetSitemapsAsync())
                .Any(p => p.SitemapId != sitemapId && string.Equals(p.Path, path.TrimStart('/'), StringComparison.OrdinalIgnoreCase));
        }

        if (routeExists)
        {
            updater.ModelState.AddModelError(Prefix, Path, S["Your permalink is already in use."]);
        }
    }

    public string GetSitemapSlug(string name)
    {
        return _slugService.Slugify(name) + Sitemap.PathExtension;
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="name"/> can be used as the name of a sitemap. The name is
    /// part of the name of the file the sitemap is cached in, so it can't contain '..', path separators or characters
    /// that are not valid in a file name on any platform. An empty name is considered valid, as it is reported as
    /// required by the editor.
    /// </summary>
    public static bool IsValidName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return true;
        }

        if (name.Contains("..", StringComparison.Ordinal) || name.IndexOfAny(InvalidCharactersForName) >= 0)
        {
            return false;
        }

        foreach (var character in name)
        {
            if (char.IsControl(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> if a sitemap that already has the given name can be imported. Unlike
    /// <see cref="IsValidName(string)"/>, it accepts the characters that are only invalid in a file name on some platforms, as these
    /// names could be used before they were validated, and the cache ignores the names it can't use.
    /// </summary>
    internal static bool IsImportableName(string name)
        => string.IsNullOrEmpty(name) ||
            (!name.Contains("..", StringComparison.Ordinal) && !name.Any(character => character is '/' or '\\' || char.IsControl(character)));
}
