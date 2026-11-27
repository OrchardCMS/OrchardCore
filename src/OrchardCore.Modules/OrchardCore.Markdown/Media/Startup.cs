using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement;
using OrchardCore.Modules;

namespace OrchardCore.Markdown.Media;

[RequireFeatures("OrchardCore.Media")]
public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddShapeTableProvider<MediaShapes>();
        services.AddScoped<IContentTypePartDefinitionDisplayDriver, MarkdownBodyPartPasteImageSettingsDriver>();
        services.AddScoped<IContentPartFieldDefinitionDisplayDriver, MarkdownFieldPasteImageSettingsDriver>();
    }
}
