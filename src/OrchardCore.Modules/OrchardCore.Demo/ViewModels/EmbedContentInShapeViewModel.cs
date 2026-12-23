using Microsoft.AspNetCore.Html;

namespace OrchardCore.Demo.ViewModels;

public class EmbedContentInShapeViewModel
{
    public IHtmlContent HtmlContent { get; set; }

    public string SomeProperty { get; set; }

    public IHtmlContent OtherContent { get; set; }
}
