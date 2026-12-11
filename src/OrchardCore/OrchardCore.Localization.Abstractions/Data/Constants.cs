namespace OrchardCore.Localization.Data;

public sealed class Constants
{
    public const char ContextSeparator = ':';

    /// <summary>
    /// The prefix of the <c>msgctxt</c> of a PO file entry that translates a data string, followed by the data
    /// localization context of the string. For instance, the entry whose <c>msgctxt</c> is <c>data:Content Types</c>
    /// translates a content type display name, which has the <c>Content Types</c> context.
    /// </summary>
    /// <remarks>
    /// These entries are the default translations of data strings: a translation entered for the site replaces them.
    /// </remarks>
    public const string PortableObjectContextPrefix = "data:";
}
