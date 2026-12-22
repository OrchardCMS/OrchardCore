using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using OrchardCore.Modules;

namespace OrchardCore.FileStorage.AmazonS3;
/// <summary>
/// Provides an <see cref="IFileStore"/> implementation that targets an underlying Amazon S3 Bucket account.
/// </summary>
public class AwsFileStore : IFileStore
{
    private readonly IClock _clock;
    private readonly AwsStorageOptions _options;
    private readonly string _basePrefix;
    private readonly IAmazonS3 _amazonS3Client;

    public string StorageName => "Amazon S3";

    public IFileStoreCapabilities Capabilities { get; } = new FileStoreCapabilities(hasHierarchicalNamespace: false, supportsAtomicMove: false);

    public AwsFileStore(IClock clock, AwsStorageOptions options, IAmazonS3 amazonS3Client)
    {
        _clock = clock;
        _options = options;
        _amazonS3Client = amazonS3Client;

        if (!string.IsNullOrEmpty(_options.BasePath))
        {
            _basePrefix = NormalizePrefix(_options.BasePath);
        }
    }

    public async Task<IFileStoreEntry> GetFileInfoAsync(string path)
    {
        try
        {
            var objectMetadata = await _amazonS3Client.GetObjectMetadataAsync(new GetObjectMetadataRequest
            {
                BucketName = _options.BucketName,
                Key = this.Combine(_basePrefix, path),
            });

            return new AwsFile(path, objectMetadata.ContentLength, objectMetadata.LastModified);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Error retrieving file info for '{path}': {ex.Message}", ex);
        }
    }

    public async Task<IFileStoreEntry> GetDirectoryInfoAsync(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return new AwsDirectory(path, _clock.UtcNow);
        }

        var awsDirectory = await _amazonS3Client.ListObjectsV2Async(new ListObjectsV2Request
        {
            BucketName = _options.BucketName,
            Prefix = NormalizePrefix(this.Combine(_basePrefix, path)),
            MaxKeys = 1,
            FetchOwner = false,
        });

        return awsDirectory.S3Objects?.Count > 0 ? new AwsDirectory(path, _clock.UtcNow) : null;
    }

    public async IAsyncEnumerable<IFileStoreEntry> GetDirectoryContentAsync(string path = null,
        bool includeSubDirectories = false)
    {
        path = this.NormalizePath(path);

        var listObjectsResponse = await _amazonS3Client.ListObjectsV2Async(new ListObjectsV2Request
        {
            BucketName = _options.BucketName,
            Delimiter = "/",
            Prefix = NormalizePrefix(this.Combine(_basePrefix, path)),
            FetchOwner = false,
        });

        foreach (var file in listObjectsResponse.S3Objects ?? [])
        {
            var itemName = Path.GetFileName(file.Key);

            if (includeSubDirectories || !string.IsNullOrEmpty(itemName))
            {
                if (string.IsNullOrEmpty(path))
                {
                    path = "/";
                }
                var itemPath = this.Combine(path, itemName);
                yield return new AwsFile(itemPath, file.Size, file.LastModified);
            }
        }

        foreach (var awsFolderPath in listObjectsResponse.CommonPrefixes ?? [])
        {
            var folderPath = awsFolderPath;
            if (!string.IsNullOrEmpty(_basePrefix))
            {
                folderPath = folderPath[(_basePrefix.Length - 1)..];
            }

            folderPath = folderPath.TrimEnd('/');
            yield return new AwsDirectory(folderPath, _clock.UtcNow);
        }
    }

    public async Task<bool> TryCreateDirectoryAsync(string path)
    {
        try
        {
            var response = await _amazonS3Client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = NormalizePrefix(this.Combine(_basePrefix, path)),
            });

            return response.IsSuccessful();
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Error creating directory '{path}': {ex.Message}", ex);
        }
    }

    public async Task<bool> TryDeleteFileAsync(string path)
    {
        try
        {
            var response = await _amazonS3Client.DeleteObjectAsync(new DeleteObjectRequest
            {
                BucketName = _options.BucketName,
                Key = this.Combine(_basePrefix, path),
            });

            return response.IsDeleteSuccessful();
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Error deleting file '{path}': {ex.Message}", ex);
        }
    }

    public async Task<bool> TryDeleteDirectoryAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new FileStoreException("Cannot delete root directory.");
        }

        var listObjectsResponse = await _amazonS3Client.ListObjectsV2Async(new ListObjectsV2Request
        {
            BucketName = _options.BucketName,
            Prefix = NormalizePrefix(this.Combine(_basePrefix, path)),
        });

        if (listObjectsResponse.S3Objects?.Count > 0)
        {
            var deleteObjectsRequest = new DeleteObjectsRequest
            {
                BucketName = _options.BucketName,
                Objects = listObjectsResponse.S3Objects
                    .Select(metadata => new KeyVersion { Key = metadata.Key }).ToList(),
            };

            var response = await _amazonS3Client.DeleteObjectsAsync(deleteObjectsRequest);
            return response.IsSuccessful();
        }

        return listObjectsResponse.IsSuccessful();
    }

    public async Task MoveFileAsync(string oldPath, string newPath)
    {
        await CopyFileAsync(oldPath, newPath);
        await TryDeleteFileAsync(oldPath);
    }

    public async Task<bool> TryMoveFileAsync(string oldPath, string newPath)
    {
        if (!await TryCopyFileAsync(oldPath, newPath))
        {
            return false;
        }

        if (!await TryDeleteFileAsync(oldPath))
        {
            throw new FileStoreException($"File '{oldPath}' was copied to '{newPath}' but the source could not be deleted.");
        }

        return true;
    }

    public async Task CopyFileAsync(string srcPath, string dstPath)
    {
        if (srcPath == dstPath)
        {
            throw new ArgumentException($"The values for {nameof(srcPath)} and {nameof(dstPath)} must not be the same.");
        }

        try
        {
            await _amazonS3Client.GetObjectMetadataAsync(new GetObjectMetadataRequest
            {
                BucketName = _options.BucketName,
                Key = this.Combine(_basePrefix, srcPath),
            });
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            throw new FileStoreException($"Cannot copy file '{srcPath}' because it does not exist.");
        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Error accessing file '{srcPath}': {ex.Message}", ex);
        }

        try
        {
            var listObjects = await _amazonS3Client.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = _options.BucketName,
                Prefix = this.Combine(_basePrefix, dstPath),
            });

            if (listObjects.S3Objects?.Count > 0)
            {
                throw new ExistsFileStoreException($"Cannot copy file '{srcPath}' because a file already exists in the new path '{dstPath}'.");
            }

            var copyObjectResponse = await _amazonS3Client.CopyObjectAsync(new CopyObjectRequest
            {
                SourceBucket = _options.BucketName,
                SourceKey = this.Combine(_basePrefix, srcPath),
                DestinationBucket = _options.BucketName,
                DestinationKey = this.Combine(_basePrefix, dstPath),
            });

            if (!copyObjectResponse.IsSuccessful())
            {
                throw new FileStoreException($"Error while copying file '{srcPath}'");
            }

        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Error while copying file '{srcPath}': {ex.Message}", ex);
        }
    }

    public async Task<bool> TryCopyFileAsync(string srcPath, string dstPath)
    {
        if (srcPath == dstPath)
        {
            throw new ArgumentException($"The values for {nameof(srcPath)} and {nameof(dstPath)} must not be the same.");
        }

        try
        {
            await using var source = await GetFileStreamAsync(srcPath);
            var response = await _amazonS3Client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = this.Combine(_basePrefix, dstPath),
                InputStream = source,
                IfNoneMatch = "*",
            });

            if (!response.IsSuccessful())
            {
                throw new FileStoreException($"Error while copying file '{srcPath}'.");
            }

            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.PreconditionFailed)
        {
            return false;
        }
        catch (FileStoreException)
        {
            throw;
        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Error while copying file '{srcPath}': {ex.Message}", ex);
        }
    }

    public async Task<Stream> GetFileStreamAsync(string path)
    {
        try
        {
            var transferUtility = new TransferUtility(_amazonS3Client);
            return await transferUtility.OpenStreamAsync(_options.BucketName, this.Combine(_basePrefix, path));
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            throw new FileStoreException($"Cannot get file stream because the file '{path}' does not exist.");
        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Error getting file stream for '{path}': {ex.Message}", ex);
        }
    }

    public Task<Stream> GetFileStreamAsync(IFileStoreEntry fileStoreEntry)
    {
        return GetFileStreamAsync(fileStoreEntry.Path);
    }

    public async Task<string> CreateFileFromStreamAsync(string path, Stream inputStream, bool overwrite = false)
    {
        try
        {
            if (!overwrite)
            {
                var listObjects = await _amazonS3Client.ListObjectsV2Async(new ListObjectsV2Request
                {
                    BucketName = _options.BucketName,
                    Prefix = this.Combine(_basePrefix, path),
                });

                if (listObjects.S3Objects?.Count > 0)
                {
                    throw new ExistsFileStoreException($"Cannot create file '{path}' because it already exists.");
                }
            }

            var response = await _amazonS3Client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = this.Combine(_basePrefix, path),
                InputStream = inputStream,
            });

            if (!response.IsSuccessful())
            {
                throw new FileStoreException($"Cannot create file '{path}'");
            }
        }
        catch (AmazonS3Exception ex)
        {
            throw new FileStoreException($"Cannot create file '{path}', S3 service threw an exception: {ex.Message}");
        }

        return path;
    }

    private static string NormalizePrefix(string prefix)
    {
        prefix = prefix.Trim('/') + '/';
        if (prefix.Length == 1)
        {
            return string.Empty;
        }

        return prefix;
    }
}
