using OrchardCore.FileStorage;

namespace OrchardCore.Media.Services;

internal static class MediaFileStorePathHelper
{
    public static bool IsValidRelativePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) ||
            path[0] is '/' or '\\' ||
            path.Contains(':') ||
            path.Contains('\0'))
        {
            return false;
        }

        // Apply the same rules on every platform, including Windows path aliases.
        return path.Split(PathExtensions.PathSeparators).All(segment =>
            !string.IsNullOrWhiteSpace(segment) &&
            !segment.EndsWith('.') &&
            !segment.EndsWith(' '));
    }

    /// <summary>
    /// Checks that a canonical physical path is strictly contained in a canonical directory path.
    /// </summary>
    /// <remarks>
    /// An ordinal comparison is used on every platform, see <see cref="Modules.FileProviders.PhysicalPathResolver"/> for why the
    /// operating system is not a reliable proxy for the case sensitivity of the file system.
    /// </remarks>
    public static bool IsWithinDirectory(string directoryPath, string physicalPath)
    {
        var directoryPrefix = Path.EndsInDirectorySeparator(directoryPath)
            ? directoryPath
            : directoryPath + Path.DirectorySeparatorChar;

        return physicalPath.StartsWith(directoryPrefix, StringComparison.Ordinal);
    }

    /// <summary>
    /// Resolves a media path, reusing the result if the same path was already resolved during this request.
    /// </summary>
    public static async Task<string> ResolveAuthorizedPathAsync(
        this IMediaFileStore fileStore,
        string path,
        MediaPathResolutionCache cache)
    {
        if (cache is null)
        {
            return await fileStore.ResolveAuthorizedPathAsync(path);
        }

        if (cache.TryGet(path, out var cached))
        {
            return cached;
        }

        var resolved = await fileStore.ResolveAuthorizedPathAsync(path);

        cache.Set(path, resolved);

        // The resolved form resolves to itself, so authorizing it again — as the nested view check does —
        // costs nothing.
        cache.Set(resolved, resolved);

        return resolved;
    }

    /// <summary>
    /// Resolves and sanitizes a media path, collapsing any path-traversal segments (e.g. <c>..</c>)
    /// against the actual file store so that the returned path can be safely used in authorization checks.
    /// </summary>
    /// <remarks>
    /// The path is never unescaped: it must be the literal path that the file store operation uses, so that the
    /// authorized path and the path that is read or written are the same. A percent sequence such as <c>%2e%2e</c>
    /// is part of a file or folder name. A path without a relative, empty or aliased segment is only normalized,
    /// without calling the file store.
    /// </remarks>
    public static async Task<string> ResolveAuthorizedPathAsync(this IMediaFileStore fileStore, string path)
    {
        path = fileStore.NormalizePath(path);

        if (string.IsNullOrEmpty(path))
        {
            return string.Empty;
        }

        // Resolving a path costs up to a few calls to the file store, which are remote calls on a cloud storage.
        if (!RequiresResolution(path))
        {
            return path;
        }

        var file = await fileStore.GetFileInfoAsync(path);
        if (file is not null)
        {
            return fileStore.NormalizePath(file.Path);
        }

        var directory = await fileStore.GetDirectoryInfoAsync(path);
        if (directory is not null)
        {
            return fileStore.NormalizePath(directory.Path);
        }

        return await ResolveNonExistingPathAsync(fileStore, path);
    }

    /// <summary>
    /// How many ancestors are probed while anchoring a path that does not exist.
    /// </summary>
    /// <remarks>
    /// The path is supplied by the caller, so without a bound a request naming a deeply nested
    /// non-existent path would cost one file-store round-trip per segment — a network call each on a
    /// remote store, and an inexpensive request to forge. Media hierarchies are far shallower than this
    /// in practice; beyond it the path is collapsed lexically instead, which anchors at the root and is
    /// the more conservative outcome.
    /// </remarks>
    private const int MaxProbedAncestors = 16;

    /// <summary>
    /// Checks whether a normalized path has a segment that a file store may not resolve to its literal value: an empty
    /// segment, <c>.</c> or <c>..</c>, or a segment ending with a dot or a white space, which Windows trims.
    /// </summary>
    private static bool RequiresResolution(string path)
    {
        foreach (var segment in path.Split('/'))
        {
            if (string.IsNullOrWhiteSpace(segment) ||
                segment.EndsWith('.') ||
                char.IsWhiteSpace(segment[^1]))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<string> ResolveNonExistingPathAsync(IMediaFileStore fileStore, string path)
    {
        var separator = fileStore.Combine("a", "b").Contains('/') ? '/' : '\\';
        var segments = path.Split(separator, StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0)
        {
            return string.Empty;
        }

        var deepest = segments.Length;
        var shallowest = Math.Max(0, deepest - MaxProbedAncestors);

        for (var i = deepest; i >= shallowest; i--)
        {
            var ancestorPath = string.Join(separator, segments[..i]);
            var ancestor = await fileStore.GetDirectoryInfoAsync(ancestorPath);
            if (ancestor is null)
            {
                continue;
            }

            return CollapseSegments(fileStore.NormalizePath(ancestor.Path), segments[i..], separator);
        }

        return CollapseSegments(string.Empty, segments, separator);
    }

    private static string CollapseSegments(string basePath, IReadOnlyList<string> extraSegments, char separator)
    {
        var resolvedSegments = new List<string>();

        if (!string.IsNullOrEmpty(basePath))
        {
            resolvedSegments.AddRange(basePath.Split(separator, StringSplitOptions.RemoveEmptyEntries));
        }

        foreach (var segment in extraSegments)
        {
            if (string.IsNullOrEmpty(segment) || segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                if (resolvedSegments.Count > 0)
                {
                    resolvedSegments.RemoveAt(resolvedSegments.Count - 1);
                }

                continue;
            }

            resolvedSegments.Add(segment);
        }

        return string.Join(separator, resolvedSegments);
    }
}
