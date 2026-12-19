using OrchardCore.ContentManagement.Metadata.Builders;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.Title.Models;
using OrchardCore.Title.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.Title;

public class TitlePartViewModelTests
{
    [Fact]
    public void GetCustomDisplayName_NoTypePartDefinition_ReturnsNull()
    {
        Assert.Null(new TitlePartViewModel().GetCustomDisplayName());
    }

    [Theory]
    // Not renamed.
    [InlineData(null, null, null)]
    [InlineData("", "", null)]
    [InlineData("   ", "\t", null)]
    // The default name, which the content type stores when the settings of the part are saved, isn't a rename.
    [InlineData("Title", null, null)]
    [InlineData(null, "Title", null)]
    [InlineData("Title", "Title", null)]
    // Renamed on the content part.
    [InlineData(null, "Subject", "Subject")]
    [InlineData("", "Subject", "Subject")]
    [InlineData("   ", "Subject", "Subject")]
    [InlineData("Title", "Subject", "Subject")]
    // Renamed on the content type, which wins over the content part.
    [InlineData("Headline", null, "Headline")]
    [InlineData("Headline", "   ", "Headline")]
    [InlineData("Headline", "Title", "Headline")]
    [InlineData("Headline", "Subject", "Headline")]
    // Only an exact match of the default name is the default.
    [InlineData("title", null, "title")]
    [InlineData("Title Part", null, "Title Part")]
    public void GetCustomDisplayName_DisplayNames_ReturnsTheRenameOrNull(string typePartDisplayName, string partDisplayName, string expected)
    {
        var model = new TitlePartViewModel
        {
            TypePartDefinition = BuildTypePart(nameof(TitlePart), typePartDisplayName, partDisplayName),
        };

        Assert.Equal(expected, model.GetCustomDisplayName());
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("Subtitle", null, "Subtitle")]
    [InlineData("Title", "Subject", "Subject")]
    public void GetCustomDisplayName_NamedPart_ReturnsTheRenameOrNull(string typePartDisplayName, string partDisplayName, string expected)
    {
        var model = new TitlePartViewModel
        {
            TypePartDefinition = BuildTypePart("Subtitle", typePartDisplayName, partDisplayName),
        };

        Assert.Equal(expected, model.GetCustomDisplayName());
    }

    private static ContentTypePartDefinition BuildTypePart(string name, string typePartDisplayName, string partDisplayName)
    {
        var partDefinition = new ContentPartDefinitionBuilder()
            .Named(nameof(TitlePart))
            .Reusable(name != nameof(TitlePart));

        if (partDisplayName is not null)
        {
            partDefinition.WithDisplayName(partDisplayName);
        }

        return new ContentTypeDefinitionBuilder()
            .WithName("Article")
            .WithPart(name, partDefinition.Build(), part =>
            {
                if (typePartDisplayName is not null)
                {
                    part.WithDisplayName(typePartDisplayName);
                }
            })
            .Build()
            .Parts
            .Single();
    }
}
