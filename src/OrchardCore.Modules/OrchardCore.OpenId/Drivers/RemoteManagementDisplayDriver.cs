using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.OpenId.ViewModels;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Builds the page of the shared remote management authentication, grouped in cards by its placement.
/// </summary>
internal sealed class RemoteManagementDisplayDriver : DisplayDriver<RemoteManagementViewModel>
{
    public override IDisplayResult Edit(RemoteManagementViewModel model, BuildEditorContext context)
    {
        return Combine(
            Initialize<RemoteManagementViewModel>("RemoteManagementStatus_Edit", m => m.Status = model.Status)
                .Location(l => l.Zone("Content", "1").Card(OpenIdLocalizationSources.Authentication, "10")),
            Initialize<RemoteManagementViewModel>("RemoteManagementClients_Edit", m =>
            {
                m.IsCliEnabled = model.IsCliEnabled;
                m.IsMcpEnabled = model.IsMcpEnabled;
            })
                .Location(l => l.Zone("Content", "2").Card(OpenIdLocalizationSources.ClientApplications, "20"))
                .RenderWhen(() => Task.FromResult(model.IsCliEnabled || model.IsMcpEnabled)));
    }
}
