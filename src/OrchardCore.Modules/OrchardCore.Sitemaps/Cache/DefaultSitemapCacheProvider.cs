using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using OrchardCore.Modules;
using OrchardCore.Modules.FileProviders;

namespace OrchardCore.Sitemaps.Cache;

public class DefaultSitemapCacheProvider : ISitemapCacheProvider
{
    // Use default stream copy buffer size to stay in gen0 garbage collection.
    private const int StreamCopyBufferSize = 81920;

    public const string SitemapCachePath = "sm-cache";

    private readonly PhysicalFileProvider _fileProvider;
    private readonly string _cacheRoot;
    private readonly ILogger _logger;

    public DefaultSitemapCacheProvider(
        IWebHostEnvironment webHostEnvironment,
        ShellSettings shellSettings,
        ILogger<DefaultSitemapCacheProvider> logger
        )
    {
        var path = GetSitemapCachePath(webHostEnvironment, shellSettings, SitemapCachePath);

        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        _fileProvider = new PhysicalFileProvider(path);
        _cacheRoot = PhysicalPathResolver.NormalizeRoot(path);

        _logger = logger;
    }

    public Task<ISitemapCacheFileResolver> GetCachedSitemapAsync(string cacheFileName)
    {
        if (!TryGetCacheFilePath(cacheFileName, out _))
        {
            return Task.FromResult<ISitemapCacheFileResolver>(null);
        }

        var fileInfo = _fileProvider.GetFileInfo(cacheFileName);
        if (fileInfo.Exists)
        {
            return Task.FromResult<ISitemapCacheFileResolver>(new PhysicalSitemapCacheFileResolver(fileInfo));
        }

        return Task.FromResult<ISitemapCacheFileResolver>(null);
    }

    public async Task SetSitemapCacheAsync(Stream stream, string cacheFileName, CancellationToken cancellationToken)
    {
        if (!TryGetCacheFilePath(cacheFileName, out var cachePath))
        {
            return;
        }

        using var fileStream = File.Create(cachePath);
        stream.Position = 0;
        await stream.CopyToAsync(fileStream, StreamCopyBufferSize, cancellationToken);
    }

    public Task CleanSitemapCacheAsync(IEnumerable<string> validCacheFileNames)
    {
        var folders = _fileProvider.GetDirectoryContents(string.Empty);
        foreach (var fileInfo in folders)
        {
            if (fileInfo.IsDirectory)
            {
                // Sitemap cache only stores files, so any folder that has been created by the user will be ignored.
                continue;
            }
            else
            {
                // Check if the file is valid and still needs to be cached.
                if (validCacheFileNames.Contains(fileInfo.Name, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!IsDirectlyInCacheRoot(fileInfo.PhysicalPath))
                {
                    continue;
                }

                try
                {
                    File.Delete(fileInfo.PhysicalPath);
                }
                catch (IOException ex)
                {
                    _logger.LogError(ex, "Error deleting cache file {Path}", fileInfo.PhysicalPath);
                }
            }
        }

        return Task.CompletedTask;
    }

    public Task ClearSitemapCacheAsync(string cacheFileName)
    {
        if (!TryGetCacheFilePath(cacheFileName, out var cachePath))
        {
            return Task.CompletedTask;
        }

        if (File.Exists(cachePath))
        {
            try
            {
                File.Delete(cachePath);
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Error deleting cache file {Path}", cachePath);
            }
        }

        return Task.CompletedTask;
    }

    public Task<bool> PurgeAllAsync()
    {
        var hasErrors = false;
        var folders = _fileProvider.GetDirectoryContents(string.Empty);
        foreach (var fileInfo in folders)
        {
            if (fileInfo.IsDirectory)
            {
                // Sitemap cache only stores files, so any folder that has been created by the user will be ignored.
                continue;
            }
            else
            {
                if (!IsDirectlyInCacheRoot(fileInfo.PhysicalPath))
                {
                    continue;
                }

                try
                {
                    File.Delete(fileInfo.PhysicalPath);
                }
                catch (IOException ex)
                {
                    _logger.LogError(ex, "Error deleting cache file {Path}", fileInfo.PhysicalPath);
                    hasErrors = true;
                }
            }
        }

        return Task.FromResult(hasErrors);
    }

    public Task<bool> PurgeAsync(string cacheFileName)
    {
        if (!TryGetCacheFilePath(cacheFileName, out var cachePath))
        {
            return Task.FromResult(true);
        }

        var failed = false;
        if (File.Exists(cachePath))
        {
            try
            {
                File.Delete(cachePath);
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Error deleting cache file {Path}", cachePath);
                failed = true;
            }
        }
        else
        {
            _logger.LogError("Cache file {Name} does not exist", cacheFileName);
            failed = true;
        }

        return Task.FromResult(failed);
    }

    public Task<IEnumerable<string>> ListAsync()
    {
        var results = new List<string>();
        var folders = _fileProvider.GetDirectoryContents(string.Empty);
        foreach (var fileInfo in folders)
        {
            if (fileInfo.IsDirectory)
            {
                // Sitemap cache only stores files, so any folder that has been created by the user will be ignored.
                continue;
            }
            else
            {
                results.Add(fileInfo.Name);
            }
        }

        return Task.FromResult<IEnumerable<string>>(results);
    }

    /// <summary>
    /// Resolves the physical path of a cache file, only if it is a file name that is directly inside the cache root
    /// folder. The cache file name is built from the sitemap name, which can't be trusted.
    /// </summary>
    private bool TryGetCacheFilePath(string cacheFileName, out string cachePath)
    {
        cachePath = null;

        if (string.IsNullOrWhiteSpace(cacheFileName) ||
            cacheFileName.IndexOfAny(PathExtensions.PathSeparators) >= 0 ||
            cacheFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !PhysicalPathResolver.TryResolve(_cacheRoot, cacheFileName, out var resolvedPath) ||
            !IsDirectlyInCacheRoot(resolvedPath))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("The sitemap cache file name '{CacheFileName}' is not valid, the sitemap cache file is ignored.", cacheFileName);
            }

            return false;
        }

        cachePath = resolvedPath;

        return true;
    }

    private bool IsDirectlyInCacheRoot(string physicalPath)
    {
        if (string.IsNullOrEmpty(physicalPath))
        {
            return false;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(physicalPath));

        return directory is not null &&
            string.Equals(Path.TrimEndingDirectorySeparator(directory) + Path.DirectorySeparatorChar, _cacheRoot, StringComparison.Ordinal);
    }

    private static string GetSitemapCachePath(IWebHostEnvironment webHostEnvironment, ShellSettings shellSettings, string cachePath)
    {
        return PathExtensions.Combine(webHostEnvironment.GetWebRootPathOrDefault(), shellSettings.Name, cachePath);
    }
}
