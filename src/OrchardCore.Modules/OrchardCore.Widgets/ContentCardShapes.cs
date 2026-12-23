using OrchardCore.ContentTypes.ViewModels;
using OrchardCore.DisplayManagement.Descriptors;

namespace OrchardCore.Widgets;

public class ContentCardShapes : ShapeTableProvider
{
    // Card Shape
    private const string ContentCardEdit = "ContentCard_Edit";

    // Frame shape
    private const string ContentCardFrame = "ContentCard_Frame";

    // Card Editor Fields
    private const string ContentCardFieldsEdit = "ContentCard_Fields_Edit";

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe(ContentCardEdit)
            .OnDisplaying(context =>
            {
                // Defines Edit Alternates for the Content Item being edited.
                if (context.Shape.Model is ContentCardViewModel { BuildEditor: true } card)
                {
                    context.Shape.AddAlternates(ContentCardAlternatesFactory.GetEditAlternates(card));
                }
            });

        builder.Describe(ContentCardFrame)
            .OnDisplaying(context =>
            {
                // Alternates for Outer Frame of ContentCard
                if (context.Shape.Model is ContentCardFrameViewModel { Card: { } card })
                {
                    context.Shape.AddAlternates(ContentCardAlternatesFactory.GetFrameAlternates(card));
                }
            });

        builder.Describe(ContentCardFieldsEdit)
           .OnDisplaying(context =>
           {
               if (context.Shape.Model is ContentCardViewModel { CollectionShapeType.Length: > 0 } card)
               {
                   context.Shape.AddAlternates(ContentCardAlternatesFactory.GetFieldsEditAlternates(card.CollectionShapeType));
               }
           });

        return ValueTask.CompletedTask;
    }
}
