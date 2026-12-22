using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations.Handlers;

/// <summary>
/// Rejects a second integration of a provider that doesn't allow several ones, whether it's created from the admin
/// or from a recipe. An integration defined in the configuration of the tenant counts as one.
/// </summary>
internal sealed class SingleInstanceIntegrationHandler : IntegrationHandlerBase
{
    private readonly IIntegrationStore _store;
    private readonly IExtensionManager _extensionManager;

    internal readonly IStringLocalizer S;

    public SingleInstanceIntegrationHandler(
        IIntegrationStore store,
        IExtensionManager extensionManager,
        IStringLocalizer<SingleInstanceIntegrationHandler> stringLocalizer)
    {
        _store = store;
        _extensionManager = extensionManager;
        S = stringLocalizer;
    }

    public override async Task ValidatingAsync(ValidatingContext<Integration> context)
    {
        var integration = context.Model;

        if (string.IsNullOrWhiteSpace(integration.ProviderName) || AllowsMultipleInstances(integration.ProviderName))
        {
            return;
        }

        var integrations = await _store.GetAllAsync();

        // Only a new integration is rejected, so that integrations created before the provider became single-instance
        // can still be edited.
        if (integrations.Any(other => other.Id == integration.Id))
        {
            return;
        }

        if (integrations.Any(other => other.Id != integration.Id && string.Equals(other.ProviderName, integration.ProviderName, StringComparison.Ordinal)))
        {
            context.Result.Fail(new ValidationResult(
                S["The '{0}' provider can only have one integration, and it already has one.", GetProviderDisplayName(integration.ProviderName)],
                [nameof(Integration.ProviderName)]));
        }
    }

    private bool AllowsMultipleInstances(string providerName)
        => FindProvider(providerName)?.AllowMultipleInstances ?? true;

    private string GetProviderDisplayName(string providerName)
        => FindProvider(providerName)?.Name ?? providerName;

    private Modules.Manifest.IntegrationProviderAttribute FindProvider(string providerName)
        => _extensionManager.GetFeatures()
            .FirstOrDefault(feature => string.Equals(feature.Id, providerName, StringComparison.Ordinal))
            ?.GetIntegrationProvider();
}
