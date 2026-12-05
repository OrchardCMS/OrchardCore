using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Integrations.Models;
using OrchardCore.Modules;

namespace OrchardCore.Integrations.Handlers;

/// <summary>
/// Populates the common properties of integrations, from the data of a recipe for instance, and validates them.
/// </summary>
internal sealed class DefaultIntegrationHandler : IntegrationHandlerBase
{
    /// <summary>
    /// The maximum length of the name of an integration.
    /// </summary>
    public const int MaxNameLength = 255;

    private readonly IIntegrationStore _store;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IClock _clock;

    internal readonly IStringLocalizer S;

    public DefaultIntegrationHandler(
        IIntegrationStore store,
        IHttpContextAccessor httpContextAccessor,
        IClock clock,
        IStringLocalizer<DefaultIntegrationHandler> stringLocalizer)
    {
        _store = store;
        _httpContextAccessor = httpContextAccessor;
        _clock = clock;
        S = stringLocalizer;
    }

    public override Task InitializingAsync(InitializingContext<Integration> context)
    {
        context.Model.CreatedUtc = _clock.UtcNow;

        var user = _httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated == true)
        {
            context.Model.OwnerId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            context.Model.Author = user.Identity.Name;
        }

        Populate(context.Model, context.Data);

        return Task.CompletedTask;
    }

    public override Task UpdatingAsync(UpdatingContext<Integration> context)
    {
        context.Model.ModifiedUtc = _clock.UtcNow;

        Populate(context.Model, context.Data);

        return Task.CompletedTask;
    }

    public override async Task ValidatingAsync(ValidatingContext<Integration> context)
    {
        var integration = context.Model;

        if (string.IsNullOrWhiteSpace(integration.Name))
        {
            context.Result.Fail(new ValidationResult(S["The name is required."], [nameof(Integration.Name)]));
        }
        else if (integration.Name.Length > MaxNameLength)
        {
            context.Result.Fail(new ValidationResult(S["The name cannot be longer than {0} characters.", MaxNameLength], [nameof(Integration.Name)]));
        }
        else
        {
            var integrations = await _store.GetAllAsync();

            if (integrations.Any(other => other.Id != integration.Id && string.Equals(other.Name, integration.Name, StringComparison.OrdinalIgnoreCase)))
            {
                context.Result.Fail(new ValidationResult(S["There is already another integration with the same name."], [nameof(Integration.Name)]));
            }
        }

        if (string.IsNullOrWhiteSpace(integration.ProviderName))
        {
            context.Result.Fail(new ValidationResult(S["The provider is required."], [nameof(Integration.ProviderName)]));
        }
    }

    private static void Populate(Integration integration, JsonNode data)
    {
        if (data is not JsonObject values)
        {
            return;
        }

        var name = values[nameof(Integration.Name)]?.GetValue<string>()?.Trim();

        if (!string.IsNullOrEmpty(name))
        {
            integration.Name = name;
        }

        if (values[nameof(Integration.IsEnabled)] is JsonValue isEnabled && isEnabled.TryGetValue<bool>(out var enabled))
        {
            integration.IsEnabled = enabled;
        }

        if (values[nameof(Integration.Properties)] is JsonObject properties)
        {
            integration.Properties ??= [];
            integration.Properties.Merge(properties);
        }
    }
}
