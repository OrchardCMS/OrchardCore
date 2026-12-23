using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;

namespace OrchardCore.Tests.Modules.OrchardCore.ContentFields.Settings;

public class DisplayDriverTestHelper
{
    // The services the drivers depend on, e.g. the localizer of the names of their cards.
    private static readonly IServiceProvider _services = new ServiceCollection()
        .AddSingleton<IStringLocalizerFactory, NullStringLocalizerFactory>()
        .AddTransient(typeof(IStringLocalizer<>), typeof(StringLocalizer<>))
        .BuildServiceProvider();

    public static ContentPartDefinition GetContentPartDefinition<TField>(Action<ContentPartFieldDefinitionBuilder> configuration)
    {
        return new ContentPartDefinitionBuilder()
            .Named("SomeContentPart")
            .WithField<TField>("SomeField", configuration)
            .Build();
    }

    public static Task<ShapeResult> GetShapeResultAsync(IContentPartFieldDefinitionDisplayDriver driver, ContentPartDefinition contentDefinition)
        => GetShapeResultAsync(contentDefinition, driver);

    public static Task<ShapeResult> GetShapeResultAsync<TDriver>(ContentPartDefinition contentDefinition)
        where TDriver : IContentPartFieldDefinitionDisplayDriver
        => GetShapeResultAsync(contentDefinition, ActivatorUtilities.CreateInstance<TDriver>(_services));

    public static async Task<ShapeResult> GetShapeResultAsync(ContentPartDefinition contentDefinition, IContentPartFieldDefinitionDisplayDriver driver)
    {
        var partFieldDefinition = contentDefinition.Fields.First();

        var editorContext = new BuildEditorContext(
            new Shape("ContentPartFieldDefinition_Edit", partFieldDefinition),
            groupId: "",
            isNew: false,
            htmlFieldPrefix: "",
            layout: null,
            updater: null);

        var result = await driver.BuildEditorAsync(partFieldDefinition, editorContext);
        await result.ApplyAsync(editorContext);

        return (ShapeResult)result;
    }
}
