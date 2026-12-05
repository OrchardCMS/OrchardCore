using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Integrations.Models;
using OrchardCore.Secrets;

namespace OrchardCore.Integrations.Drivers;

/// <summary>
/// Lets the credentials kept in the settings of integrations be moved to secrets, for every credential described
/// with <c>services.AddIntegrationCredential()</c>.
/// </summary>
internal sealed class IntegrationSecretMigrationDisplayDriver : DisplayDriver<SecretMigration>
{
    private readonly IIntegrationManager _integrationManager;
    private readonly ISecretManager _secretManager;
    private readonly IDataProtectionProvider _dataProtectionProvider;
    private readonly IAuthorizationService _authorizationService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IntegrationCredentialOptions _options;

    internal readonly IStringLocalizer S;

    public IntegrationSecretMigrationDisplayDriver(
        IIntegrationManager integrationManager,
        ISecretManager secretManager,
        IDataProtectionProvider dataProtectionProvider,
        IAuthorizationService authorizationService,
        IHttpContextAccessor httpContextAccessor,
        IOptions<IntegrationCredentialOptions> options,
        IStringLocalizer<IntegrationSecretMigrationDisplayDriver> stringLocalizer)
    {
        _integrationManager = integrationManager;
        _secretManager = secretManager;
        _dataProtectionProvider = dataProtectionProvider;
        _authorizationService = authorizationService;
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
        S = stringLocalizer;
    }

    // Several drivers edit the same migration, so each one binds its own fields.
    protected override void BuildPrefix(SecretMigration model, string htmlFieldPrefix)
    {
        base.BuildPrefix(model, htmlFieldPrefix);
        Prefix += ".Integrations";
    }

    public override async Task<IDisplayResult> EditAsync(SecretMigration migration, BuildEditorContext context)
    {
        var items = await GetItemsAsync();

        if (items.Count == 0 || !await AuthorizeAsync())
        {
            return null;
        }

        var results = new List<IDisplayResult>();

        foreach (var item in items)
        {
            results.Add(Initialize<SecretMigrationItemViewModel>("SecretMigrationItem_Edit", model =>
            {
                model.Group = item.Integration.Name;
                model.DisplayName = item.Credential.DisplayName;
                model.SecretName = GetDefaultSecretName(item);
            }).Prefix(GetItemPrefix(item))
            .Differentiator($"Integration_{item.Integration.Id}_{item.Credential.ValueProperty}")
            .Location("Content"));
        }

        return Combine(results);
    }

    public override async Task<IDisplayResult> UpdateAsync(SecretMigration migration, UpdateEditorContext context)
    {
        var items = await GetItemsAsync();

        if (items.Count == 0 || !await AuthorizeAsync())
        {
            return null;
        }

        foreach (var item in items)
        {
            var model = new SecretMigrationItemViewModel();
            await context.Updater.TryUpdateModelAsync(model, GetItemPrefix(item));

            if (!model.Migrate)
            {
                continue;
            }

            var integrationId = item.Integration.Id;
            var credential = item.Credential;

            // The settings reference the secret once every selected credential is saved.
            await migration.MoveToSecretAsync(
                _secretManager,
                _dataProtectionProvider.CreateProtector(credential.ProtectorName),
                item.ProtectedValue,
                model.SecretName,
                S["{0}: {1}", item.Integration.Name, credential.DisplayName],
                async secretName =>
                {
                    // Several credentials of the same integration may be moved, so it's loaded again each time.
                    var integration = await _integrationManager.FindByIdAsync(integrationId);

                    if (integration?.Properties[credential.SettingsName] is not JsonObject settings)
                    {
                        return;
                    }

                    settings[credential.SecretNameProperty] = secretName;
                    settings[credential.ValueProperty] = null;

                    await _integrationManager.UpdateAsync(integration);
                });
        }

        return await EditAsync(migration, context);
    }

    private async Task<List<MigrationItem>> GetItemsAsync()
    {
        var items = new List<MigrationItem>();

        if (_options.Credentials.Count == 0)
        {
            return items;
        }

        foreach (var integration in await _integrationManager.GetAllAsync())
        {
            // The credentials of the integrations defined in the configuration are kept there.
            if (integration.IsReadOnly)
            {
                continue;
            }

            foreach (var credential in _options.Credentials)
            {
                if (!string.Equals(credential.ProviderName, integration.ProviderName, StringComparison.Ordinal)
                    || integration.Properties?[credential.SettingsName] is not JsonObject settings)
                {
                    continue;
                }

                var protectedValue = GetString(settings, credential.ValueProperty);
                var secretName = GetString(settings, credential.SecretNameProperty);

                if (!string.IsNullOrWhiteSpace(protectedValue) && string.IsNullOrWhiteSpace(secretName))
                {
                    items.Add(new MigrationItem(integration, credential, protectedValue));
                }
            }
        }

        return items;
    }

    private string GetItemPrefix(MigrationItem item)
        => $"{Prefix}.{item.Integration.Id}.{item.Credential.ValueProperty}";

    private static string GetDefaultSecretName(MigrationItem item)
        => IntegrationSecretNames.Suggest(item.Credential.SecretNamePrefix, item.Integration.Name, item.Credential.ValueProperty);

    private static string GetString(JsonObject settings, string property)
        => settings[property] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private Task<bool> AuthorizeAsync()
        => _authorizationService.AuthorizeAsync(_httpContextAccessor.HttpContext?.User, IntegrationPermissions.ManageIntegrations);

    private sealed record MigrationItem(Integration Integration, IntegrationCredential Credential, string ProtectedValue);
}
