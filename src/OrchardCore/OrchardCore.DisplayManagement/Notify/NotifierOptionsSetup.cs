using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Shell.Configuration;

namespace OrchardCore.DisplayManagement.Notify;

/// <summary>
/// Binds the <see cref="NotifierOptions"/> from the <c>Notifier</c> section of the tenant configuration.
/// </summary>
internal sealed class NotifierOptionsSetup : IConfigureOptions<NotifierOptions>
{
    private readonly IShellConfiguration _shellConfiguration;

    public NotifierOptionsSetup(IShellConfiguration shellConfiguration)
    {
        _shellConfiguration = shellConfiguration;
    }

    public void Configure(NotifierOptions options)
        => _shellConfiguration.GetSection("Notifier").Bind(options);
}
