using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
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
/// An integration is matched by its <c>Id</c> when one is given, then by its <c>Name</c>.
/// </remarks>
public sealed class IntegrationsStep : NamedRecipeStepHandler
{
    public const string RecipeStepName = "Integrations";

    private readonly IIntegrationManager _integrationManager;
    private readonly IExtensionManager _extensionManager;
    private readonly IShellFeaturesManager _shellFeaturesManager;

    internal readonly IStringLocalizer S;

    public IntegrationsStep(
        IIntegrationManager integrationManager,
        IExtensionManager extensionManager,
        IShellFeaturesManager shellFeaturesManager,
        IStringLocalizer<IntegrationsStep> stringLocalizer)
        : base(RecipeStepName)
    {
        _integrationManager = integrationManager;
        _extensionManager = extensionManager;
        _shellFeaturesManager = shellFeaturesManager;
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

            if (!string.IsNullOrEmpty(id))
            {
                integration = await _integrationManager.FindByIdAsync(id);
            }

            if (integration is null && !string.IsNullOrEmpty(name))
            {
                integration = await _integrationManager.FindByNameAsync(name);
            }

            if (integration is not null)
            {
                if (integration.IsReadOnly)
                {
                    context.Errors.Add(S["The integration '{0}' is defined in the configuration of the tenant and can't be changed by a recipe.", integration.Name]);

                    continue;
                }

                await _integrationManager.UpdateAsync(integration, item);

                providersToEnable.Add(integration.ProviderName);

                continue;
            }

            var providerName = item[nameof(Integration.ProviderName)]?.GetValue<string>();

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

            integration = await _integrationManager.NewAsync(providerName, item);

            if (!string.IsNullOrEmpty(id))
            {
                integration.Id = id;
            }

            var result = await _integrationManager.ValidateAsync(integration);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    context.Errors.Add(error.ErrorMessage);
                }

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
}
