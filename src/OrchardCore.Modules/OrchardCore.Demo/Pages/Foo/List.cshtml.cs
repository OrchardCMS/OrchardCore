using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using OrchardCore.Modules;
using YesSql;

namespace OrchardCore.Demo.Pages;

[Feature("OrchardCore.Demo.Foo")]
public class ListModel : PageModel
{
    private readonly IContentManager _contentManager;
    private readonly ISession _session;

    public string Title { get; private set; }
    public IEnumerable<ContentItem> Items { get; private set; }

    [BindProperty]
    public string Text { get; set; }

    public ListModel(
        IContentManager contentManager,
        ISession session)
    {
        _contentManager = contentManager;
        _session = session;
    }

    public async Task OnGetAsync(string _)
    {
        var query = _session.Query<ContentItem, ContentItemIndex>()
            .With<ContentItemIndex>(x => x.ContentType == "Foo" && x.Published);

        Items = await query.ListAsync();
        Title = "Foo List";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var contentItem = await _contentManager.NewAsync("Foo");

        // Dynamic syntax
        contentItem.Content.TestContentPartA.Line = Text;
        await _contentManager.CreateAsync(contentItem);

        return RedirectToPage();
    }
}
