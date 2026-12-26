using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell.Configuration;

namespace OrchardCore.ContentTypes;

/// <summary>
/// Binds the <see cref="ContentTypesCookieOptions"/> from the tenant configuration, and gives the default value to
/// every name that is not configured.
/// </summary>
internal sealed class ContentTypesCookieOptionsSetup : IConfigureOptions<ContentTypesCookieOptions>, IPostConfigureOptions<ContentTypesCookieOptions>
{
    private readonly IShellConfiguration _shellConfiguration;

    public ContentTypesCookieOptionsSetup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public void Configure(ContentTypesCookieOptions options)
        => _shellConfiguration.GetSection("Cookies:ContentTypes").Bind(options);

    public void PostConfigure(string name, ContentTypesCookieOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ListGrouping))
        {
            options.ListGrouping = ContentTypesCookieOptions.DefaultListGrouping;
        }
    }
}
