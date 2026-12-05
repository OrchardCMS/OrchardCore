namespace OrchardCore.Tests.Modules.OrchardCore.Integrations;

internal sealed class PassThroughStringLocalizer<T> : IStringLocalizer<T>
{
    public LocalizedString this[string name] => new(name, name);

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            return new(name, string.Format(CultureInfo.InvariantCulture, name, arguments));
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
}
