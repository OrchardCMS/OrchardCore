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
        var segments = CollapseSegments(path.Split(separator, StringSplitOptions.RemoveEmptyEntries));
        var resolvedPath = string.Empty;

        // The existing folders are resolved from the root, stopping at the first missing one since nothing exists below it. The
        // path comes from the caller, so the number of calls to the file store must depend on the depth of the existing folders
        // and not on the number of segments of the path.
        for (var i = 0; i < segments.Count; i++)
        {
            var folder = await fileStore.GetDirectoryInfoAsync(Join(resolvedPath, segments[i], separator));
            if (folder is null)
            {
                return Join(resolvedPath, string.Join(separator, segments.Skip(i)), separator);
            }

            resolvedPath = fileStore.NormalizePath(folder.Path);
        }

        return resolvedPath;
    }

    private static string Join(string basePath, string path, char separator)
        => string.IsNullOrEmpty(basePath) ? path : basePath + separator + path;

    private static List<string> CollapseSegments(IEnumerable<string> segments)
    {
        var resolvedSegments = new List<string>();

        foreach (var segment in segments)
        {
            if (segment == ".")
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

        return resolvedSegments;
    }
}
