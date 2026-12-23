using OrchardCore.DisplayManagement;

namespace OrchardCore.Contents;

internal static class ContentsMetadataAlternatesFactory
{
    private static readonly AlternateCache<(string Stereotype, string DisplayType)> s_metadata = new(BuildAlternates);

    public static AlternateSet GetAlternates(string stereotype, string displayType)
        => s_metadata.Get((stereotype ?? string.Empty, displayType ?? string.Empty));

    private static AlternateSet BuildAlternates((string Stereotype, string DisplayType) key)
    {
        var (stereotype, displayType) = key;
        var hasStereotype = !string.IsNullOrWhiteSpace(stereotype) && !string.Equals("Content", stereotype, StringComparison.OrdinalIgnoreCase);

        // [Stereotype]__ContentsMetadata e.g. Widget__ContentsMetadata
        AlternateSet alternates = hasStereotype ? [$"{stereotype}__ContentsMetadata"] : [];

        if (displayType is "" or OrchardCoreConstants.DisplayType.Detail)
        {
            return alternates;
        }

        // ContentsMetadata_[DisplayType] e.g. ContentsMetadata_Summary
        alternates = alternates.Add($"ContentsMetadata_{displayType}");

        // [Stereotype]_[DisplayType]__ContentsMetadata e.g. Widget_Summary__ContentsMetadata
        return hasStereotype
            ? alternates.Add($"{stereotype}_{displayType}__ContentsMetadata")
            : alternates;
    }
}
