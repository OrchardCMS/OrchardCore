using System.Collections.Concurrent;
using Lucene.Net.Index;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell;
using OrchardCore.Indexing.Models;
using OrchardCore.Modules;
using OrchardCore.Lucene;
using OrchardCore.Lucene.Models;
using OrchardCore.Lucene.Services;
using Directory = System.IO.Directory;
using LDirectory = Lucene.Net.Store.Directory;
using LuceneLock = Lucene.Net.Store.Lock;
using OpenMode = Lucene.Net.Index.OpenMode;

namespace OrchardCore.Lucene.Core;

public sealed class LuceneIndexStore : ILuceneIndexStore, IDisposable
{
    private static readonly char[] _directorySeparators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private readonly ConcurrentDictionary<string, IndexReaderPool> _indexPools = new();
    private readonly ConcurrentDictionary<string, IndexWriterWrapper> _writers = new();
    private readonly ConcurrentDictionary<string, DateTime> _timestamps = new();

    private readonly object _lock = new();

    private readonly string _rootPath;
    private readonly string _normalizedRootPath;
    private readonly IClock _clock;
    private readonly LuceneAnalyzerManager _analyzerManager;
    private readonly ILogger<LuceneIndexStore> _logger;

    private bool _disposed;

    public LuceneIndexStore(
        IClock clock,
        ShellSettings shellSettings,
        IOptions<ShellOptions> shellOptions,
        LuceneAnalyzerManager analyzerManager,
        ILogger<LuceneIndexStore> logger)
    {
        _clock = clock;
        _analyzerManager = analyzerManager;
        _logger = logger;
        _rootPath = PathExtensions.Combine(
                shellOptions.Value.ShellsApplicationDataPath,
                shellOptions.Value.ShellsContainerName,
                shellSettings.Name, "Lucene");
        Directory.CreateDirectory(_rootPath);
        _normalizedRootPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_rootPath));
    }

    public Task<bool> ExistsAsync(string indexFullName)
    {
        ArgumentException.ThrowIfNullOrEmpty(indexFullName);

        try
        {
            var path = GetFullPath(indexFullName);

            return Task.FromResult(Directory.Exists(path));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking existence of index: {IndexFullName}", indexFullName);

            return Task.FromResult(false);
        }
    }

    public Task<bool> RemoveAsync(IndexProfile index)
    {
        ArgumentNullException.ThrowIfNull(index);

        var removed = false;

        lock (_lock)
        {
            if (_writers.TryGetValue(index.Id, out var writer))
            {
                writer.IsClosing = true;
                writer.Dispose();
            }

            if (_indexPools.TryRemove(index.Id, out var reader))
            {
                reader.Dispose();
            }

            _timestamps.TryRemove(index.Id, out _);

            string indexFolder = null;

            try
            {
                indexFolder = GetFullPath(index.IndexFullName);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "The folder of the index '{IndexFullName}' was not deleted, as its name is not valid.", index.IndexFullName);
            }

            if (indexFolder is not null && Directory.Exists(indexFolder))
            {
                try
                {
                    Directory.Delete(indexFolder, true);
                }
                catch { }
            }

            removed = _writers.TryRemove(index.Id, out _);
        }

        return Task.FromResult(removed);
    }

    public async Task SearchAsync(IndexProfile index, Func<IndexSearcher, Task> searcher)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(searcher);

        if (!await ExistsAsync(index.IndexFullName))
        {
            return;
        }

        using (var reader = GetReader(index))
        {
            var indexSearcher = new IndexSearcher(reader.IndexReader);
            await searcher(indexSearcher);
        }

        _timestamps.AddOrUpdate(index.Id, _clock.UtcNow, (key, oldValue) => _clock.UtcNow);
    }

    public Task WriteAndClose(IndexProfile index)
        => WriteAsync(index, null, true);

    public Task WriteAsync(IndexProfile index, Action<IndexWriter> action)
        => WriteAsync(index, action, false);

    private Task WriteAsync(IndexProfile index, Action<IndexWriter> action, bool close)
    {
        if (!_writers.TryGetValue(index.Id, out var writer))
        {
            var analyzerName = LuceneConstants.DefaultAnalyzer;
            if (index.TryGet<LuceneIndexMetadata>(out var metadata) && !string.IsNullOrEmpty(metadata.AnalyzerName))
            {
                analyzerName = metadata.AnalyzerName;
            }

            var defaultVersion = LuceneConstants.DefaultVersion;
            if (index.TryGet<LuceneIndexDefaultQueryMetadata>(out var queryMetadata))
            {
                defaultVersion = queryMetadata.DefaultVersion;
            }

            var analyzer = _analyzerManager.CreateAnalyzer(analyzerName);

            lock (_lock)
            {
                if (!_writers.TryGetValue(index.Id, out writer))
                {
                    var directory = CreateDirectory(index.IndexFullName);
                    var config = new IndexWriterConfig(defaultVersion, analyzer)
                    {
                        OpenMode = OpenMode.CREATE_OR_APPEND,
                        WriteLockTimeout = LuceneLock.LOCK_POLL_INTERVAL * 3,
                    };

                    writer = new IndexWriterWrapper(directory, config);

                    if (close)
                    {
                        if (action is not null)
                        {
                            action.Invoke(writer);

                            writer.Commit();

                            if (_indexPools.TryRemove(index.Id, out var pool))
                            {
                                pool.MakeDirty();
                                pool.Release();
                            }
                        }

                        writer.Dispose();

                        _timestamps.AddOrUpdate(index.Id, _clock.UtcNow, (key, oldValue) => _clock.UtcNow);

                        return Task.CompletedTask;
                    }

                    _writers.AddOrUpdate(index.Id, writer, (key, oldValue) => writer);
                }
            }
        }

        if (writer.IsClosing)
        {
            return Task.CompletedTask;
        }

        if (action is not null)
        {
            action.Invoke(writer);
            writer.Commit();
            if (_indexPools.TryRemove(index.Id, out var pool))
            {
                pool.MakeDirty();
                pool.Release();
            }
        }

        _timestamps.AddOrUpdate(index.Id, _clock.UtcNow, (key, oldValue) => _clock.UtcNow);

        return Task.CompletedTask;
    }

    private IndexReaderPool.IndexReaderLease GetReader(IndexProfile index)
    {
        var pool = _indexPools.GetOrAdd(index.Id, n =>
        {
            var path = new DirectoryInfo(GetFullPath(index.IndexFullName));

            // Lucene is not thread safe on this call.
            lock (_lock)
            {
                var directory = FSDirectory.Open(path);

                var reader = DirectoryReader.Open(directory);

                return new IndexReaderPool(reader);
            }
        });

        return pool.Acquire();
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="indexFullName"/> can be used as the name of a Lucene index,
    /// that is, it is not empty and does not only contain dots and white spaces, which would resolve to the root
    /// folder of the indices or to one of its parents, e.g. "." or "..".
    /// </summary>
    public static bool IsValidIndexName(string indexFullName)
    {
        if (string.IsNullOrWhiteSpace(indexFullName))
        {
            return false;
        }

        foreach (var character in indexFullName)
        {
            if (character != '.' && !char.IsWhiteSpace(character))
            {
                return true;
            }
        }

        return false;
    }

    private string GetFullPath(string indexFullName)
    {
        if (!IsValidIndexName(indexFullName))
        {
            throw new ArgumentException($"The index name '{indexFullName}' is not a valid Lucene index name.", nameof(indexFullName));
        }

        // Encode illegal filesystem name characters (e.g. "/" becomes "_47"), to prevent unwanted subdirectory creation
        // or path traversal attacks. This way each index is one-to-one mapped to a single directory directly inside the
        // root path.
        var charactersToReplace = Path.GetInvalidFileNameChars();
        var safeNameCharacters = indexFullName
            .Select(character => charactersToReplace.Contains(character) ? $"_{(int)character}" : character.ToString());
        var safeName = string.Join(string.Empty, safeNameCharacters);

        // An index whose name contains a path separator, e.g. "blog/en", used to be stored in nested folders, e.g.
        // "Lucene/blog/en". Keep using that folder while it exists, so that the index doesn't have to be rebuilt. Once
        // it's removed, e.g. when the index is rebuilt, the index is stored in the encoded folder.
        if (!string.Equals(safeName, indexFullName, StringComparison.Ordinal) &&
            TryGetLegacyFullPath(indexFullName, out var legacyFullPath))
        {
            return legacyFullPath;
        }

        var fullPath = Path.GetFullPath(Path.Combine(_normalizedRootPath, safeName));

        // Ensure that the index folder is directly inside the root folder, so that removing an index can never delete
        // the root folder, one of its parents, or any folder outside of it.
        var parentPath = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(fullPath));

        if (parentPath is null ||
            !string.Equals(Path.TrimEndingDirectorySeparator(parentPath), _normalizedRootPath, StringComparison.Ordinal))
        {
            throw new ArgumentException($"The index name '{indexFullName}' resolves to a folder outside of the index root folder.", nameof(indexFullName));
        }

        return fullPath;
    }

    /// <summary>
    /// Gets the existing folder of an index whose name contains path separators, as it was stored before index names
    /// were encoded, e.g. "Lucene/blog/en" for "blog/en". The folder must be inside the index root, and each segment of
    /// the name must be a valid folder name, so that it can't resolve to the root folder, one of its parents, or
    /// another location.
    /// </summary>
    private bool TryGetLegacyFullPath(string indexFullName, out string legacyFullPath)
    {
        legacyFullPath = null;

        if (Path.IsPathRooted(indexFullName))
        {
            return false;
        }

        var invalidCharacters = Path.GetInvalidFileNameChars();

        foreach (var segment in indexFullName.Split(_directorySeparators))
        {
            if (!IsValidIndexName(segment) || segment.IndexOfAny(invalidCharacters) >= 0)
            {
                return false;
            }
        }

        var fullPath = Path.GetFullPath(Path.Combine(_normalizedRootPath, indexFullName));

        if (!fullPath.StartsWith(_normalizedRootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            !Directory.Exists(fullPath))
        {
            return false;
        }

        legacyFullPath = fullPath;

        return true;
    }

    private FSDirectory CreateDirectory(string indexFullName)
    {
        lock (_lock)
        {
            var path = new DirectoryInfo(GetFullPath(indexFullName));

            if (!path.Exists)
            {
                path.Create();
            }

            return FSDirectory.Open(path);
        }
    }

    /// <summary>
    /// Releases all readers and writers. This can be used after some time of inactivity to free resources.
    /// </summary>
    private void FreeReaderWriter()
    {
        lock (_lock)
        {
            foreach (var writer in _writers)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Freeing writer for: '{IndexName}'.", writer.Key);
                }

                writer.Value.IsClosing = true;
                writer.Value.Dispose();
            }

            foreach (var reader in _indexPools)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Freeing reader for: '{IndexName}'.", reader.Key);
                }

                reader.Value.Dispose();
            }

            _writers.Clear();
            _indexPools.Clear();
            _timestamps.Clear();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        FreeReaderWriter();

        GC.SuppressFinalize(this);
    }

    ~LuceneIndexStore()
    {
        if (_disposed)
        {
            return;
        }

        FreeReaderWriter();
    }
}

internal sealed class IndexWriterWrapper : IndexWriter
{
    public IndexWriterWrapper(LDirectory directory, IndexWriterConfig config)
        : base(directory, config)
    {
        IsClosing = false;
    }

    public bool IsClosing { get; set; }
}

internal sealed class IndexReaderPool : IDisposable
{
    private bool _dirty;
    private int _count;
    private readonly IndexReader _reader;

    public IndexReaderPool(IndexReader reader)
    {
        _reader = reader;
    }

    public void MakeDirty()
    {
        _dirty = true;
    }

    public IndexReaderLease Acquire()
    {
        return new IndexReaderLease(this, _reader);
    }

    public void Release()
    {
        if (_dirty && _count == 0)
        {
            _reader.Dispose();
        }
    }

    public void Dispose()
    {
        _reader.Dispose();
    }

    public readonly struct IndexReaderLease : IDisposable
    {
        private readonly IndexReaderPool _pool;

        public IndexReaderLease(IndexReaderPool pool, IndexReader reader)
        {
            _pool = pool;
            Interlocked.Increment(ref _pool._count);
            IndexReader = reader;
        }

        public IndexReader IndexReader { get; }

        public void Dispose()
        {
            Interlocked.Decrement(ref _pool._count);
            _pool.Release();
        }
    }
}
