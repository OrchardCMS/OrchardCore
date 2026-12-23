using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.OpenId.ViewModels;

namespace OrchardCore.OpenId.Drivers;

/// <summary>
/// Builds the editor of an MCP client registered manually, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class RemoteManagementMcpClientDisplayDriver : DisplayDriver<RemoteManagementMcpViewModel>
{
    public override IDisplayResult Edit(RemoteManagementMcpViewModel model, BuildEditorContext context)
    {
        return Initialize<RemoteManagementMcpViewModel>("RemoteManagementMcpClient_Edit", m =>
        {
            m.ClientId = model.ClientId;
            m.RedirectUris = model.RedirectUris;
            m.IsConfigured = model.IsConfigured;
        }).Location(l => l.Zone("Content", "1").Card(OpenIdLocalizationSources.ClientApplication, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(RemoteManagementMcpViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix, m => m.ClientId, m => m.RedirectUris);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates.
    protected override void BuildPrefix(RemoteManagementMcpViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
