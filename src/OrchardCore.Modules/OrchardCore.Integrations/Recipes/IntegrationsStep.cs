using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.Environment.Extensions;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Integrations.Models;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;

namespace OrchardCore.Integrations.Recipes;

/// <summary>
/// Creates or updates integrations, and enables the features of their providers.
/// </summary>
/// <remarks>
/// <code>
/// {
///   "name": "Integrations",
///   "Integrations": [
///     {
///       "Name": "Company SMTP",
///       "ProviderName": "OrchardCore.Email.Smtp",
///       "IsEnabled": true,
///       "Properties": { "SmtpSettings": { "DefaultSender": "noreply@example.com", "Host": "smtp.example.com" } }
///     }
///   ]
/// }
/// </code>
/// An integration is matched by its <c>Id</c> when one is given, then by its <c>Name</c>, and must have the same
/// provider. A provider that can only have one integration has its integration updated whatever its name. A credential described with <c>services.AddIntegrationCredential()</c> is written in clear text, protected
/// as exported by a deployment plan, or referenced with the name of a secret.
/// </remarks>
public sealed class IntegrationsStep : NamedRecipeStepHandler
{
    public const string RecipeStepName = "Integrations";

    private readonly IIntegrationManager _integrationManager;
    private readonly IExtensionManager _extensionManager;
    private readonly IShellFeaturesManager _shellFeaturesManager;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IntegrationCredentialOptions _credentialOptions;

    internal readonly IStringLocalizer S;

    public IntegrationsStep(
        IIntegrationManager integrationManager,
        IExtensionManager extensionManager,
        IShellFeaturesManager shellFeaturesManager,
        IDataProtectionProvider dataProtectionProvider,
        IOptions<IntegrationCredentialOptions> credentialOptions,
        IStringLocalizer<IntegrationsStep> stringLocalizer)
        : base(RecipeStepName)
    {
        _integrationManager = integrationManager;
        _extensionManager = extensionManager;
        _shellFeaturesManager = shellFeaturesManager;
        _dataProtectionProvider = dataProtectionProvider;
        _credentialOptions = credentialOptions.Value;
        S = stringLocalizer;
    }

    protected override async Task HandleAsync(RecipeExecutionContext context)
    {
        if (context.Step[StepName] is not JsonArray items)
        {
            return;
        }

        var providersToEnable = new HashSet<string>(StringComparer.Ordinal);

        foreach (var item in items.OfType<JsonObject>())
        {
            Integration integration = null;

            var id = item[nameof(Integration.Id)]?.GetValue<string>();
            var name = item[nameof(Integration.Name)]?.GetValue<string>();
            var providerName = item[nameof(Integration.ProviderName)]?.GetValue<string>();

            if (!string.IsNullOrEmpty(id))
            {
                integration = await _integrationManager.FindByIdAsync(id);
            }

            if (integration is null && !string.IsNullOrEmpty(name))
            {
                integration = await _integrationManager.FindByNameAsync(name);
            }

            // A provider that can only have one integration has the one it already has updated.
            if (integration is null && !string.IsNullOrEmpty(providerName) && !AllowsMultipleInstances(providerName))
            {
                var existing = (await _integrationManager.GetByProviderAsync(providerName)).FirstOrDefault();

                if (existing is not null)
                {
                    integration = await _integrationManager.FindByIdAsync(existing.Id);
                }
            }

            if (integration is not null)
            {
                if (integration.IsReadOnly)
                {
                    context.Errors.Add(S["The integration '{0}' is defined in the configuration of the tenant and can't be changed by a recipe.", integration.Name]);

                    continue;
                }

                if (!string.IsNullOrEmpty(providerName) && !string.Equals(providerName, integration.ProviderName, StringComparison.Ordinal))
                {
                    context.Errors.Add(S["The integration '{0}' uses the provider '{1}', not '{2}'. The integration will not be updated.", integration.Name, integration.ProviderName, providerName]);

                    continue;
                }

                ProtectCredentials(item, integration.ProviderName);

                // The integration is validated with the values of the recipe before it's updated.
                var candidate = integration.Clone();
                ApplyName(candidate, item);

                if (!await ValidateAsync(candidate, context))
                {
                    continue;
                }

                await _integrationManager.UpdateAsync(integration, item);

                providersToEnable.Add(integration.ProviderName);

                continue;
            }

            if (string.IsNullOrEmpty(providerName))
            {
                context.Errors.Add(S["The provider of the integration '{0}' is missing. The integration will not be imported.", name ?? id]);

                continue;
            }

            if (!_extensionManager.GetFeatures().Any(feature => feature.Id == providerName && feature.IsIntegrationProvider()))
            {
                context.Errors.Add(S["Could not find an integration provider named '{0}'. The integration '{1}' will not be imported.", providerName, name ?? id]);

                continue;
            }

            ProtectCredentials(item, providerName);

            integration = await _integrationManager.NewAsync(providerName, item);

            if (!string.IsNullOrEmpty(id))
            {
                integration.Id = id;
            }

            if (!await ValidateAsync(integration, context))
            {
                continue;
            }

            await _integrationManager.CreateAsync(integration);

            providersToEnable.Add(providerName);
        }

        if (providersToEnable.Count > 0)
        {
            var features = (await _shellFeaturesManager.GetAvailableFeaturesAsync())
                .Where(feature => providersToEnable.Contains(feature.Id));

            // The features the providers depend on are enabled with them.
            await _shellFeaturesManager.EnableFeaturesAsync(features, force: true);
        }
    }

    private bool AllowsMultipleInstances(string providerName)
        => _extensionManager.GetFeatures()
            .FirstOrDefault(feature => feature.Id == providerName)
            ?.GetIntegrationProvider()?.AllowMultipleInstances ?? true;

    private async Task<bool> ValidateAsync(Integration integration, RecipeExecutionContext context)
    {
        var result = await _integrationManager.ValidateAsync(integration);

        foreach (var error in result.Errors)
        {
            context.Errors.Add(error.ErrorMessage);
        }

        return result.Succeeded;
    }

    private void ProtectCredentials(JsonObject item, string providerName)
        => IntegrationCredentialProtection.ProtectClearTextCredentials(
            item[nameof(Integration.Properties)] as JsonObject,
            providerName,
            _credentialOptions.Credentials,
            _dataProtectionProvider,
            skipProtectedValues: true);

    private static void ApplyName(Integration integration, JsonObject item)
    {
        var name = item[nameof(Integration.Name)]?.GetValue<string>()?.Trim();

        if (!string.IsNullOrEmpty(name))
        {
            integration.Name = name;
        }
    }
}
