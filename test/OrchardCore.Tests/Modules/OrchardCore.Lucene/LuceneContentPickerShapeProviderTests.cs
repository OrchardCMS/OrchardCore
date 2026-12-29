using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Lucene;

namespace OrchardCore.Tests.Modules.OrchardCore.Lucene;

public class LuceneContentPickerShapeProviderTests
{
    [Theory]
    [InlineData("Lucene", "<option value=\"Lucene\" selected=\"selected\">&lt;b&gt;Lucene&lt;/b&gt;</option>")]
    [InlineData("", "<option value=\"Lucene\">&lt;b&gt;Lucene&lt;/b&gt;</option>")]
    public void RenderOption_LocalizedNameWithHtml_EncodesName(string editor, string expected)
    {
        // Arrange
        var localizer = new Mock<IStringLocalizer<LuceneContentPickerShapeProvider>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns<string>(name => new LocalizedString(name, $"<b>{name}</b>"));

        var shape = new Shape();
        shape.Properties["Editor"] = editor;

        // Act
        IHtmlContent option = new LuceneContentPickerShapeProvider(localizer.Object).ContentPickerField_Option__Lucene(shape);

        // Assert
        using var writer = new StringWriter();
        option.WriteTo(writer, HtmlEncoder.Default);

        Assert.Equal(expected, writer.ToString());
    }
}
