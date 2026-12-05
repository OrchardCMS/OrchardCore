using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations;

/// <summary>
/// Handles the events of the life cycle of integrations: initializing, validating, creating, updating and deleting.
/// </summary>
/// <remarks>
/// A feature consuming integrations, such as Email, uses a handler to refresh its services when one of its
/// integrations changes. A provider uses a handler to initialize or validate the settings of its integrations.
/// Register a handler with <c>services.AddIntegrationHandler&lt;THandler&gt;()</c>.
/// </remarks>
public interface IIntegrationHandler : IModelHandler<Integration>
{
}
