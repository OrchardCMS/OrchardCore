using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;

namespace OrchardCore.Deployment;

public sealed class ResourceManagementOptionsConfiguration : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest s_manifest;

    static ResourceManagementOptionsConfiguration()
    {
        s_manifest = new ResourceManifest();

        s_manifest
            .DefineScript("deployment-import")
            .SetDependencies("codemirror", "codemirror-addon-display-autorefresh", "codemirror-mode-javascript")
            .SetUrl("~/OrchardCore.Deployment/Scripts/import/import.min.js", "~/OrchardCore.Deployment/Scripts/import/import.js")
            .SetAttribute("type", "module")
            .SetVersion("1.0.0");
    }

    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(s_manifest);
    }
}
