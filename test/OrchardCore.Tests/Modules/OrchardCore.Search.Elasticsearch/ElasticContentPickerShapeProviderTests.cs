using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.Elasticsearch;

namespace OrchardCore.Tests.Modules.OrchardCore.Elasticsearch;

public class ElasticContentPickerShapeProviderTests
{
    [Theory]
    [InlineData("Elasticsearch", "<option value=\"Elasticsearch\" selected=\"selected\">&lt;b&gt;Elasticsearch&lt;/b&gt;</option>")]
    [InlineData("", "<option value=\"Elasticsearch\">&lt;b&gt;Elasticsearch&lt;/b&gt;</option>")]
    public void RenderOption_LocalizedNameWithHtml_EncodesName(string editor, string expected)
    {
        // Arrange
        var localizer = new Mock<IStringLocalizer<ElasticContentPickerShapeProvider>>();
        localizer.Setup(l => l[It.IsAny<string>()])
            .Returns<string>(name => new LocalizedString(name, $"<b>{name}</b>"));

        var shape = new Shape();
        shape.Properties["Editor"] = editor;

        // Act
        IHtmlContent option = new ElasticContentPickerShapeProvider(localizer.Object).ContentPickerField_Option__Elasticsearch(shape);

        // Assert
        using var writer = new StringWriter();
        option.WriteTo(writer, HtmlEncoder.Default);

        Assert.Equal(expected, writer.ToString());
    }
}
