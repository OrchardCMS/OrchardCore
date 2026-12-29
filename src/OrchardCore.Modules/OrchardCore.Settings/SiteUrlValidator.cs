using System.Buffers;

namespace OrchardCore.Settings;

/// <summary>
/// Validates the base URLs of the site settings, the site base URL and the CDN base URL.
/// </summary>
internal static class SiteUrlValidator
{
    // Characters that aren't allowed unescaped in a URL, or that could end an HTML attribute or start a character
    // reference in it, as the CDN base URL is written unencoded in the tags of scripts and stylesheets.
    private static readonly SearchValues<char> s_unsafeCharacters = SearchValues.Create("\"&<>\\^`{|}");

    private static readonly SearchValues<char> s_schemeDelimiters = SearchValues.Create(":/?#");

    /// <summary>
    /// Checks if the provided <paramref name="url"/> is a suitable base URL: an absolute HTTP or HTTPS URL without a
    /// query or a fragment, made only of characters allowed in a URL.
    /// </summary>
    /// <param name="url">The raw value to validate.</param>
    public static bool IsValidBaseUrl(string url)
    {
        return HasOnlySafeCharacters(url) &&
            Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            IsHttpScheme(uri.Scheme) &&
            string.IsNullOrEmpty(uri.Query) &&
            string.IsNullOrEmpty(uri.Fragment);
    }

    /// <summary>
    /// Checks if the provided <paramref name="url"/> can be prefixed to the URLs of resources written unencoded in
    /// HTML attributes. Unlike <see cref="IsValidBaseUrl(string)"/>, it accepts the values stored before the base URLs
    /// were validated, such as a path or a protocol-relative URL, as long as they can't inject markup or use a scheme
    /// other than HTTP or HTTPS.
    /// </summary>
    /// <param name="url">The raw value to check.</param>
    public static bool IsSafeToRender(string url)
    {
        if (!HasOnlySafeCharacters(url))
        {
            return false;
        }

        var schemeEnd = url.AsSpan().IndexOfAny(s_schemeDelimiters);

        // A value without a scheme, like '/cdn' or '//cdn.example.com', is relative to the page.
        if (schemeEnd <= 0 || url[schemeEnd] != ':')
        {
            return true;
        }

        return IsHttpScheme(url[..schemeEnd]);
    }

    private static bool HasOnlySafeCharacters(string url)
    {
        if (string.IsNullOrEmpty(url) || url.AsSpan().ContainsAny(s_unsafeCharacters))
        {
            return false;
        }

        foreach (var c in url)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsHttpScheme(string scheme)
    {
        return scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
            scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }
}
