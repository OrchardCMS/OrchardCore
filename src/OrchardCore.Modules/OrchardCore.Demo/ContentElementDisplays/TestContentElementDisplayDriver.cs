using System.Globalization;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display.ContentDisplay;
using OrchardCore.Demo.Models;
using OrchardCore.Demo.ViewModels;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace OrchardCore.Demo.ContentElementDisplays;

public sealed class TestContentElementDisplayDriver : ContentDisplayDriver
{
    private static int s_creating;
    private static int s_processing;

    public override IDisplayResult Display(ContentItem contentItem, BuildDisplayContext context)
    {
        if (!contentItem.TryGet<TestContentPartA>(out var testContentPart))
        {
            return null;
        }

        return Combine(
            // The model is created with the shape.
            View("TestContentPartA", new TestContentPartAViewModel { Line = testContentPart.Line })
                .Location(OrchardCoreConstants.DisplayType.Detail, "Content"),
            // A shape without a model, in another zone.
            View("LowerDoll").Location(OrchardCoreConstants.DisplayType.Detail, "Footer"),
            // A shape created only when it is placed, and whose model is completed only when it isn't cached.
            Factory("TestContentPartA", static () =>
                new Shape("TestContentPartA", new TestContentPartAViewModel
                {
                    Creating = (s_creating++).ToString(CultureInfo.InvariantCulture),
                })
                .OnDisplaying(static shape =>
                {
                    shape.GetModel<TestContentPartAViewModel>().Processing = (s_processing++).ToString(CultureInfo.InvariantCulture);

                    return ValueTask.CompletedTask;
                }))
                .Location(OrchardCoreConstants.DisplayType.Detail, "Content")
                .Cache("lowerdoll2", cache => cache.WithExpiryAfter(TimeSpan.FromSeconds(5))),
            // The model is initialized when the shape is placed.
            Initialize<TestContentPartAViewModel>("TestContentPartA", model => model.Line = "Initialized model")
                .Location(OrchardCoreConstants.DisplayType.Detail, "Content:2"),
            // A cached shape.
            View("LowerDoll")
                .Location(OrchardCoreConstants.DisplayType.Detail, "/Footer")
                .Cache("lowerdoll", cache => cache.WithExpiryAfter(TimeSpan.FromSeconds(5)))
            );
    }

    public override IDisplayResult Edit(ContentItem contentItem, BuildEditorContext context)
    {
        if (!contentItem.TryGet<TestContentPartA>(out var testContentPart))
        {
            return null;
        }

        return View("TestContentPartA_Edit", testContentPart).Location("Content");
    }

    public override async Task<IDisplayResult> UpdateAsync(ContentItem contentItem, UpdateEditorContext context)
    {
        if (!contentItem.TryGet<TestContentPartA>(out var testContentPart))
        {
            return null;
        }

        await context.Updater.TryUpdateModelAsync(testContentPart, "");

        if (testContentPart.Line.EndsWith(' '))
        {
            context.Updater.ModelState.AddModelError(nameof(testContentPart.Line), "Value cannot end with a space");
        }
        else
        {
            contentItem.Apply(testContentPart);
        }

        return View("TestContentPartA_Edit", testContentPart).Location("Content");
    }
}
