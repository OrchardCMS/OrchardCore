using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.OpenId.ViewModels;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Builds the editor of an existing OpenID application, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class EditOpenIdApplicationDisplayDriver : DisplayDriver<EditOpenIdApplicationViewModel>
{
    public override IDisplayResult Edit(EditOpenIdApplicationViewModel model, BuildEditorContext context)
    {
        return Combine(
            View("EditOpenIdApplicationGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
            View("EditOpenIdApplicationFlows_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(OpenIdLocalizationSources.Flows, "20")),

            // The scripts of the page show the redirect settings when a flow uses them.
            View("EditOpenIdApplicationAuthorization_Edit", model)
                .Location(l => l.Zone("Content", "3").Card(OpenIdLocalizationSources.Authorization, "30")),
            View("EditOpenIdApplicationScopes_Edit", model)
                .Location(l => l.Zone("Content", "4").Card(OpenIdLocalizationSources.AllowedScopes, "40")),

            // The scripts of the page show the roles when the client credentials flow is allowed.
            View("EditOpenIdApplicationRoles_Edit", model)
                .Location(l => l.Zone("Content", "5").Card(OpenIdLocalizationSources.ClientCredentialsRoles, "50")));
    }

    public override async Task<IDisplayResult> UpdateAsync(EditOpenIdApplicationViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.DisplayName,
            m => m.Type,
            m => m.ClientId,
            m => m.ClientSecret,
            m => m.AllowIntrospectionEndpoint,
            m => m.AllowRevocationEndpoint,
            m => m.AllowAuthorizationCodeFlow,
            m => m.AllowImplicitFlow,
            m => m.AllowHybridFlow,
            m => m.AllowPasswordFlow,
            m => m.AllowClientCredentialsFlow,
            m => m.AllowRefreshTokenFlow,
            m => m.RedirectUris,
            m => m.AllowLogoutEndpoint,
            m => m.PostLogoutRedirectUris,
            m => m.RequireProofKeyForCodeExchange,
            m => m.RequirePushedAuthorizationRequests,
            m => m.ConsentType,
            m => m.ScopeEntries,
            m => m.RoleEntries);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(EditOpenIdApplicationViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
