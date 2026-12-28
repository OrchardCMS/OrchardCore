using YesSql;

namespace OrchardCore.Templates.Models;

/// <summary>
/// Sets the type name a document is stored with in the database. YesSql finds a document by its type name, which includes
/// the name of its assembly by default, so a document whose type moved to another assembly has to keep its original name.
/// </summary>
/// <remarks>
/// Contrary to <see cref="SimplifiedTypeNameAttribute"/>, it isn't inherited: a type deriving from a document is stored
/// with its own name, and never replaces the document it derives from.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class StoredTypeNameAttribute : SimplifiedTypeNameAttribute
{
    public StoredTypeNameAttribute(string name)
        : base(name)
    {
    }
}
