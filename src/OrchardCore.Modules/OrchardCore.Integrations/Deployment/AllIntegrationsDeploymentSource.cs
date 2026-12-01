using System.Text.Json.Nodes;
using OrchardCore.Deployment;
using OrchardCore.Integrations.Recipes;

namespace OrchardCore.Integrations.Deployment;

/// <summary>
/// Exports all the integrations, with their settings, as an <c>Integrations</c> recipe step.
/// </summary>
/// <remarks>
/// Credentials kept in the settings are exported as they are stored: protected with the Data Protection keys of the
/// source tenant, or as references to secrets.
/// </remarks>
public sealed class AllIntegrationsDeploymentSource : DeploymentSourceBase<AllIntegrationsDeploymentStep>
{
    private readonly IIntegrationStore _store;

    public AllIntegrationsDeploymentSource(IIntegrationStore store)
    {
        _store = store;
    }

    protected override async Task ProcessAsync(AllIntegrationsDeploymentStep step, DeploymentPlanResult result)
    {
        var items = new JsonArray();

        // The integrations defined in the configuration of the tenant belong to that configuration.
        var integrations = (await _store.GetAllAsync())
            .Where(integration => !integration.IsReadOnly)
            .OrderBy(integration => integration.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var integration in integrations)
        {
            items.Add(new JsonObject
            {
                ["Id"] = integration.Id,
                ["Name"] = integration.Name,
                ["ProviderName"] = integration.ProviderName,
                ["IsEnabled"] = integration.IsEnabled,
                ["Properties"] = integration.Properties?.DeepClone() ?? new JsonObject(),
            });
        }

        result.Steps.Add(new JsonObject
        {
            ["name"] = IntegrationsStep.RecipeStepName,
            [IntegrationsStep.RecipeStepName] = items,
        });
    }
}
