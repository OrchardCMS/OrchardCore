using System.Text;
using Microsoft.Extensions.Primitives;

namespace System.IO;

public static class PathExtensions
{
    public static readonly char[] PathSeparators = ['/', '\\'];
    private const string CurrentDirectoryToken = ".";
    private const string ParentDirectoryToken = "..";

    /// <summary>
    /// Combines two path parts.
    /// </summary>
    public static string Combine(string path, string other = null)
    {
        if (string.IsNullOrWhiteSpace(other))
        {
            return path;
        }

        if (other[0] is '\\' or '/' || Path.IsPathFullyQualified(other))
        {
            // "other" is already an app-rooted path. Return it as-is.
            return other;
        }

        string result;

        var index = path.LastIndexOfAny(PathSeparators);

        if (index != path.Length - 1)
        {
            // If the first ends in a trailing slash e.g. "/Home/", assume it's a directory.
            result = path + "/" + other;
        }
        else
        {
            result = string.Concat(path.AsSpan(0, index + 1), other);
        }

        return result;
    }

    /// <summary>
    /// Combines multiple path parts.
    /// </summary>
    public static string Combine(string path, params string[] others)
    {
        var result = path;

        for (var i = 0; i < others.Length; i++)
        {
            result = Combine(result, others[i]);
        }

        return result;
    }

    /// <summary>
    /// Resolves relative segments in a path. An empty path is returned unchanged.
    /// </summary>
    public static string ResolvePath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        
        if (path.Length == 0)
        {
            return path;
        }

        var isWindows = OperatingSystem.IsWindows();
        
        // Normalize paths on Windows.
        if (isWindows)
        {
            path = path.Replace('/', Path.DirectorySeparatorChar);
        }
        
        var pathSegment = new StringSegment(path);
        if (path[0] == PathSeparators[0] || path[0] == PathSeparators[1])
        {
            // Leading slashes (e.g. "/Views/Index.cshtml") always generate an empty first token. Ignore these
            // for purposes of resolution.
            pathSegment = pathSegment.Subsegment(1);
        }

        var tokenizer = new StringTokenizer(pathSegment, PathSeparators);
        var requiresResolution = false;
        foreach (var segment in tokenizer)
        {
            // Determine if we need to do any path resolution.
            // We need to resolve paths with multiple path separators (e.g "//" or "\\") or, directory traversals e.g. ("../" or "./").
            if (segment.Length == 0 ||
                segment.Equals(ParentDirectoryToken) ||
                segment.Equals(CurrentDirectoryToken) ||
                (isWindows && segment.Value?.Contains(':') == true))
            {
                requiresResolution = true;
                break;
            }
        }

        if (!requiresResolution)
        {
            return path;
        }

        var pathSegments = new List<StringSegment>();
        foreach (var segment in tokenizer)
        {
            if (segment.Length == 0)
            {
                // Ignore multiple directory separators
                continue;
            }
            if (segment.Equals(ParentDirectoryToken))
            {
                if (pathSegments.Count == 0)
                {
                    // Don't resolve the path if we ever escape the file system root. We can't reason about it in a
                    // consistent way.
                    return path;
                }
                pathSegments.RemoveAt(pathSegments.Count - 1);
            }
            else if (segment.Equals(CurrentDirectoryToken))
            {
                // We already have the current directory
                continue;
            }
            else
            {
                pathSegments.Add(segment);
            }
        }

        var builder = new StringBuilder();
        for (var i = 0; i < pathSegments.Count; i++)
        {
            var segment = pathSegments[i];

            // On Windows, a first segment such as "C:" is the root of the path, which isn't preceded by a separator.
            // A segment containing ':' anywhere else is kept in place, rather than rebasing the path onto another
            // drive (e.g. "foo/D:/x" would otherwise resolve to "D:\x"), so that IsOutsideOfBasePath() rejects it.
            if (i > 0 || !isWindows || segment.Value?.Contains(':') != true)
            {
                builder.Append(Path.DirectorySeparatorChar);
            }

            builder.Append(segment.Buffer, segment.Offset, segment.Length);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Gets the full path of a unique file in the system's temporary directory.
    /// </summary>
    /// <remarks>
    /// The generated file name does not contain an extension.
    /// </remarks>
    public static string GetTempFileName()
        => Combine(Path.GetTempPath(), Path.GetRandomFileName());

    /// <summary>
    /// Returns <see langword="true"/> if the <paramref name="path"/> is outside of <paramref name="basePath"/>. If the
    /// <paramref name="path"/> is relative, it's first combined with the <paramref name="basePath"/>.
    /// </summary>
    /// <remarks>
    /// A path on another root than <paramref name="basePath"/>, e.g. another drive, is outside of it. On Windows, a
    /// path containing ':' below <paramref name="basePath"/>, which would name a drive or an alternate data stream, is
    /// also considered to be outside of it.
    /// </remarks>
    public static bool IsOutsideOfBasePath(string basePath, string path)
    {
        var absolutePath = Path.IsPathFullyQualified(path) ? path : ResolvePath(Combine(basePath, path));
        var relativePath = Path.GetRelativePath(basePath, absolutePath);

        // Path.GetRelativePath() returns the path unchanged when its root differs from the base path's.
        if (Path.IsPathRooted(relativePath) || !HaveSameRoot(basePath, absolutePath))
        {
            return true;
        }

        if (OperatingSystem.IsWindows() && relativePath.Contains(':'))
        {
            return true;
        }

        // Only a ".." segment leaves the base path: a name like "..hidden.jpg" is inside of it.
        return relativePath == ParentDirectoryToken ||
            (relativePath.StartsWith(ParentDirectoryToken, StringComparison.Ordinal) &&
            Array.IndexOf(PathSeparators, relativePath[ParentDirectoryToken.Length]) >= 0);
    }

    private static bool HaveSameRoot(string basePath, string path)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        return string.Equals(
            Path.GetPathRoot(Path.GetFullPath(basePath)),
            Path.GetPathRoot(Path.GetFullPath(path)),
            comparison);
    }
}
