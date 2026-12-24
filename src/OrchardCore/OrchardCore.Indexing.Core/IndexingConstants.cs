namespace OrchardCore.Indexing.Core;

public static class IndexingConstants
{
    public const string ContentsIndexSource = "Content";

    /// <summary>
    /// The name of the job that synchronizes an index with its source, registered by the Indexing feature.
    /// </summary>
    public const string SynchronizeJobName = "IndexSynchronize";

    public static class Feature
    {
        public const string Area = "OrchardCore.Indexing";

        public const string Worker = "OrchardCore.Indexing.Worker";
    }
}
