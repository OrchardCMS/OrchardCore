using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.OpenId.ViewModels;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Builds the page of the authentication of the Pomi CLI, grouped in cards by its placement.
/// </summary>
internal sealed class RemoteManagementCliDisplayDriver : DisplayDriver<RemoteManagementCliViewModel>
{
    public override IDisplayResult Edit(RemoteManagementCliViewModel model, BuildEditorContext context)
    {
        return Initialize<RemoteManagementCliViewModel>("RemoteManagementCliStatus_Edit", m => m.IsConfigured = model.IsConfigured)
            .Location(l => l.Zone("Content", "1").Card(OpenIdLocalizationSources.Authentication, "10"));
    }
}
