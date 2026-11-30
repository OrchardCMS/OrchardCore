using Microsoft.Extensions.Localization;

namespace OrchardCore.Media.Core.Helpers;

/// <summary>
/// Provides helper methods for formatting file sizes.
/// </summary>
public sealed class FileSizeHelper
{
    private readonly IStringLocalizer<FileSizeHelper> S;

    public FileSizeHelper(IStringLocalizer<FileSizeHelper> localizer)
    {
        S = localizer;
    }

    /// <summary>
    /// Formats the given file size in bytes into a human-readable string with appropriate units.
    /// </summary>
    /// <param name="bytes">The file size in bytes.</param>
    /// <param name="digits">The number of fractional digits in the size value.</param>
    /// <returns>A human-readable string representing the file size.</returns>
    public string FormatSize(long bytes, int digits = 2)
    {
        if (bytes < 0 && bytes > long.MinValue)
        {
            return "-" + FormatSize(-bytes, digits);
        }

        if (bytes == 0)
        {
            return S["{0} KB", 0];
        }

        var magnitude = (int)Math.Log(bytes, 1024);
        var adjustedSize = Math.Round(bytes / Math.Pow(1024, magnitude), digits);

        return magnitude switch
        {
            0 => S["{0} B", adjustedSize],
            1 => S["{0} KB", adjustedSize],
            2 => S["{0} MB", adjustedSize],
            3 => S["{0} GB", adjustedSize],
            4 => S["{0} TB", adjustedSize],
            5 => S["{0} PB", adjustedSize],
            _ => S["{0} EB", adjustedSize]
        };
    }
}
