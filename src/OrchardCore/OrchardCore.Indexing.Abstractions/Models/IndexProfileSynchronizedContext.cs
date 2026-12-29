namespace OrchardCore.Indexing.Models;

public sealed class IndexProfileSynchronizedContext
{
    public IndexProfile IndexProfile { get; }

    /// <summary>
    /// Gets the token that is cancelled when the synchronization should stop, such as when a more recent one of the same
    /// index replaces it.
    /// </summary>
    public CancellationToken CancellationToken { get; }

    public IndexProfileSynchronizedContext(IndexProfile indexProfile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(indexProfile);

        IndexProfile = indexProfile;
        CancellationToken = cancellationToken;
    }
}
