using YesSql;

namespace OrchardCore.Data;

/// <summary>
/// Sets the type name a document is stored with in the database. YesSql finds a document by its type name, which includes
/// the name of its assembly by default, so a document whose type moved to another assembly has to keep its original name.
/// </summary>
/// <remarks>
/// Contrary to <see cref="SimplifiedTypeNameAttribute"/>, it isn't inherited: a type deriving from a document is stored
/// with its own name, and never replaces the document it derives from.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class StoredTypeNameAttribute : SimplifiedTypeNameAttribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StoredTypeNameAttribute"/> class.
    /// </summary>
    /// <param name="name">The original name of the type and its assembly, e.g. <c>MyModule.Models.MyDocument, MyModule</c>.</param>
    public StoredTypeNameAttribute(string name)
        : base(name)
    {
    }
}
