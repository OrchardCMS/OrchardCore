using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;

namespace OrchardCore.Integrations;

/// <summary>
/// A base class for <see cref="IIntegrationHandler"/> implementations, whose methods do nothing by default.
/// </summary>
public abstract class IntegrationHandlerBase : ModelHandlerBase<Integration>, IIntegrationHandler
{
}
