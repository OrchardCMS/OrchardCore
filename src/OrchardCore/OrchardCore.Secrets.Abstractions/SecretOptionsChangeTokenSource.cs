using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace OrchardCore.Secrets;

/// <summary>
/// An <see cref="IOptionsChangeTokenSource{TOptions}"/> that rebuilds the options read through an
/// <see cref="IOptionsMonitor{TOptions}"/> when a secret changes, for options configured from secrets.
/// </summary>
/// <remarks>
/// When the Secrets feature is not enabled, no change is ever notified.
/// </remarks>
/// <typeparam name="TOptions">The type of the options to rebuild.</typeparam>
public sealed class SecretOptionsChangeTokenSource<TOptions> : IOptionsChangeTokenSource<TOptions>
    where TOptions : class
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a change token source for the default options name.
    /// </summary>
    /// <param name="serviceProvider">The service provider of the tenant.</param>
    public SecretOptionsChangeTokenSource(IServiceProvider serviceProvider)
        : this(serviceProvider, Microsoft.Extensions.Options.Options.DefaultName)
    {
    }

    internal SecretOptionsChangeTokenSource(IServiceProvider serviceProvider, string name)
    {
        _serviceProvider = serviceProvider;
        Name = name ?? Microsoft.Extensions.Options.Options.DefaultName;
    }

    /// <summary>
    /// Gets the name of the options rebuilt by this token source.
    /// </summary>
    public string Name { get; }

    /// <inheritdoc />
    public IChangeToken GetChangeToken()
        => _serviceProvider.GetService<ISecretChangeTokenProvider>()?.GetChangeToken() ?? NullChangeToken.Singleton;
}
