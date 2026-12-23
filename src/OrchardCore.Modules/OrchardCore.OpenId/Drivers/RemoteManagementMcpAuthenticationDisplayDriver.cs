using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.OpenId.ViewModels;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Builds the page of the authentication of the MCP clients, grouped in cards by its placement.
/// </summary>
internal sealed class RemoteManagementMcpAuthenticationDisplayDriver : DisplayDriver<RemoteManagementMcpAuthenticationViewModel>
{
    public override IDisplayResult Edit(RemoteManagementMcpAuthenticationViewModel model, BuildEditorContext context)
    {
        return Initialize<RemoteManagementMcpAuthenticationViewModel>("RemoteManagementMcpStatus_Edit", m =>
        {
            m.IsReady = model.IsReady;
            m.AllowDynamicClientRegistration = model.AllowDynamicClientRegistration;
        }).Location(l => l.Zone("Content", "1").Card(OpenIdLocalizationSources.Authentication, "10"));
    }
}
