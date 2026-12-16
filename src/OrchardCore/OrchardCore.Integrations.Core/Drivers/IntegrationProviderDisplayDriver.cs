using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Entities;
using OrchardCore.Integrations.Models;
using OrchardCore.Secrets;

namespace OrchardCore.Integrations.Drivers;

/// <summary>
/// The base class of the display drivers editing the settings of the integrations of a provider.
/// </summary>
/// <typeparam name="TSettings">
/// The settings of the provider, kept in the properties of each integration under the name of the type.
/// </typeparam>
/// <remarks>
/// <para>
/// The driver only applies to the integrations of its provider. Its fields are bound under the name of the settings,
/// e.g. <c>Integration.SmtpSettings.Host</c>, as every driver of the integration editor shares the prefix of the
/// integration. The settings are loaded from the integration before <see cref="EditSettingsAsync"/> and
/// <see cref="UpdateSettingsAsync"/>, and saved to it after <see cref="UpdateSettingsAsync"/>.
/// </para>
/// <para>
/// The integrations defined in the configuration of the tenant are read-only: their editor is shown, but their
/// settings are never updated.
/// </para>
/// </remarks>
public abstract class IntegrationProviderDisplayDriver<TSettings> : DisplayDriver<Integration>
    where TSettings : new()
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="IntegrationProviderDisplayDriver{TSettings}"/> class.
    /// </summary>
    /// <param name="providerName">The technical name of the provider, the identifier of the feature declaring it.</param>
    /// <param name="serviceProvider">The services of the current tenant, used to update the credentials.</param>
    protected IntegrationProviderDisplayDriver(string providerName, IServiceProvider serviceProvider)
    {
        ArgumentException.ThrowIfNullOrEmpty(providerName);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        ProviderName = providerName;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Gets the technical name of the provider whose integrations the driver edits.
    /// </summary>
    protected string ProviderName { get; }

    /// <inheritdoc/>
    protected override void BuildPrefix(Integration model, string htmlFieldPrefix)
    {
        base.BuildPrefix(model, htmlFieldPrefix);
        Prefix += "." + typeof(TSettings).Name;
    }

    /// <inheritdoc/>
    public sealed override Task<IDisplayResult> EditAsync(Integration integration, BuildEditorContext context)
    {
        if (!IsProviderOf(integration))
        {
            return Task.FromResult<IDisplayResult>(null);
        }

        return EditSettingsAsync(integration, integration.GetOrCreate<TSettings>(), context);
    }

    /// <inheritdoc/>
    public sealed override async Task<IDisplayResult> UpdateAsync(Integration integration, UpdateEditorContext context)
    {
        if (!IsProviderOf(integration))
        {
            return null;
        }

        // The integrations of the configuration can't be changed from the admin.
        if (!integration.IsReadOnly)
        {
            var settings = integration.GetOrCreate<TSettings>();

            await UpdateSettingsAsync(integration, settings, context);

            integration.Put(settings);
        }

        return await EditAsync(integration, context);
    }

    /// <summary>
    /// Builds the editor of the settings of an integration of the provider.
    /// </summary>
    /// <param name="integration">The integration.</param>
    /// <param name="settings">The settings of the integration.</param>
    /// <param name="context">The context of the editor.</param>
    protected virtual Task<IDisplayResult> EditSettingsAsync(Integration integration, TSettings settings, BuildEditorContext context)
        => Task.FromResult(EditSettings(integration, settings, context));

    /// <summary>
    /// Builds the editor of the settings of an integration of the provider, when it doesn't need to be asynchronous.
    /// </summary>
    /// <param name="integration">The integration.</param>
    /// <param name="settings">The settings of the integration.</param>
    /// <param name="context">The context of the editor.</param>
    protected virtual IDisplayResult EditSettings(Integration integration, TSettings settings, BuildEditorContext context)
        => null;

    /// <summary>
    /// Binds and validates the posted editor, and changes the settings of an integration of the provider, which are
    /// saved to the integration afterwards. Errors are added to the model state of the updater.
    /// </summary>
    /// <param name="integration">The integration.</param>
    /// <param name="settings">The settings of the integration, to change.</param>
    /// <param name="context">The context of the update.</param>
    protected abstract Task UpdateSettingsAsync(Integration integration, TSettings settings, UpdateEditorContext context);

    /// <summary>
    /// Applies a posted credential, rendered with the <c>&lt;secret-input&gt;</c> tag helper, to its current values:
    /// a new value is protected, an empty value keeps the current one, and a secret is referenced by its name.
    /// </summary>
    /// <param name="input">The posted credential.</param>
    /// <param name="context">The context of the update, whose model state receives the errors.</param>
    /// <param name="propertyName">The name of the property of the view model holding the credential.</param>
    /// <param name="protectorName">The purpose of the Data Protection protector of the value.</param>
    /// <param name="protectedValue">The protected value currently kept in the settings.</param>
    /// <param name="secretName">The name of the secret currently referenced by the settings.</param>
    /// <returns>The values to keep in the settings when <see cref="SecretInputResult.Succeeded"/> is <see langword="true"/>.</returns>
    protected Task<SecretInputResult> UpdateCredentialAsync(
        SecretInputViewModel input,
        UpdateEditorContext context,
        string propertyName,
        string protectorName,
        string protectedValue,
        string secretName)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentException.ThrowIfNullOrEmpty(protectorName);

        var protector = _serviceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector(protectorName);

        return (input ?? new SecretInputViewModel()).UpdateAsync(new SecretInputUpdateContext(
            _serviceProvider,
            protector,
            context.Updater.ModelState,
            $"{Prefix}.{propertyName}")
        {
            ProtectedValue = protectedValue,
            SecretName = secretName,
        });
    }

    /// <summary>
    /// Whether an integration is an integration of the provider.
    /// </summary>
    /// <param name="integration">The integration.</param>
    protected bool IsProviderOf(Integration integration)
        => string.Equals(integration?.ProviderName, ProviderName, StringComparison.Ordinal);
}
