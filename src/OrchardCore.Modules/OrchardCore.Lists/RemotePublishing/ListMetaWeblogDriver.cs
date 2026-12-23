using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.ContentManagement.Display.Models;
using OrchardCore.ContentManagement.Display.ViewModels;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Lists.Models;
using OrchardCore.Modules;

namespace OrchardCore.Lists.RemotePublishing;

[RequireFeatures("OrchardCore.RemotePublishing")]
public sealed class ListMetaWeblogDriver : ContentPartDisplayDriver<ListPart>
{
    public override IDisplayResult Display(ListPart listPart, BuildPartDisplayContext context)
    {
        return View("ListPart_RemotePublishing", new ContentItemViewModel(listPart.ContentItem)).Location("Content");
    }
}
