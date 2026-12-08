using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Title.Models;
using OrchardCore.Title.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.Title;

public class TitlePartViewModelTests
{
    [Fact]
    public void GetCustomDisplayName_PartNotRenamed_ReturnsNull()
    {
        var model = new TitlePartViewModel
        {
            TypePartDefinition = BuildTypePart(new ContentPartDefinition(nameof(TitlePart)), _ => { }),
        };

        Assert.Null(model.GetCustomDisplayName());
    }

    [Fact]
    public void GetCustomDisplayName_NoTypePartDefinition_ReturnsNull()
    {
        Assert.Null(new TitlePartViewModel().GetCustomDisplayName());
    }

    [Fact]
    public void GetCustomDisplayName_RenamedOnContentType_ReturnsTypePartDisplayName()
    {
        var model = new TitlePartViewModel
        {
            TypePartDefinition = BuildTypePart(new ContentPartDefinition(nameof(TitlePart)), part => part.WithDisplayName("Subject")),
        };

        Assert.Equal("Subject", model.GetCustomDisplayName());
    }

    [Fact]
    public void GetCustomDisplayName_RenamedOnContentPart_ReturnsPartDisplayName()
    {
        var partDefinition = new ContentPartDefinitionBuilder()
            .Named(nameof(TitlePart))
            .WithDisplayName("Subject")
            .Build();

        var model = new TitlePartViewModel
        {
            TypePartDefinition = BuildTypePart(partDefinition, _ => { }),
        };

        Assert.Equal("Subject", model.GetCustomDisplayName());
    }

    [Fact]
    public void GetCustomDisplayName_RenamedOnBoth_ContentTypeWins()
    {
        var partDefinition = new ContentPartDefinitionBuilder()
            .Named(nameof(TitlePart))
            .WithDisplayName("Subject")
            .Build();

        var model = new TitlePartViewModel
        {
            TypePartDefinition = BuildTypePart(partDefinition, part => part.WithDisplayName("Headline")),
        };

        Assert.Equal("Headline", model.GetCustomDisplayName());
    }

    private static ContentTypePartDefinition BuildTypePart(ContentPartDefinition partDefinition, Action<ContentTypePartDefinitionBuilder> configuration)
        => new ContentTypeDefinitionBuilder()
            .Named("Article")
            .WithPart(nameof(TitlePart), partDefinition, configuration)
            .Build()
            .Parts
            .First();
}
