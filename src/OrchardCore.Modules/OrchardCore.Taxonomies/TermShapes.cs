using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Mvc.Utilities;
using OrchardCore.Taxonomies.Models;
using OrchardCore.Taxonomies.ViewModels;

namespace OrchardCore.Taxonomies;

public class TermShapes : ShapeTableProvider
{
    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        // Add standard alternates to a TermPart because it is rendered by a content display driver not a part display driver.
        builder.Describe("TermPart")
            .OnDisplaying(context =>
            {
                context.Shape.AddAlternates(TermAlternatesFactory.GetTermPartAlternates(
                    context.Shape.GetContentItem()?.ContentType,
                    context.Shape.DisplayType));
            });

        builder.Describe("Term")
            .OnDisplaying(async context =>
            {
                var shape = context.Shape;
                var term = shape.GetModel<TermViewModel>();

                if (string.IsNullOrEmpty(term?.TaxonomyContentItemId) && string.IsNullOrEmpty(term?.Alias))
                {
                    return;
                }

                shape.Classes.Add("term");

                // The terms are loaded when the shape is rendered, so nothing is loaded when the shape is cached.
                var contentManager = context.ServiceProvider.GetRequiredService<IContentManager>();
                var handleManager = context.ServiceProvider.GetRequiredService<IContentHandleManager>();

                var taxonomyContentItemId = !string.IsNullOrEmpty(term.Alias)
                    ? await handleManager.GetContentItemIdAsync(term.Alias)
                    : term.TaxonomyContentItemId;

                if (taxonomyContentItemId == null)
                {
                    return;
                }

                var taxonomyContentItem = await contentManager.GetAsync(taxonomyContentItemId);

                if (taxonomyContentItem == null)
                {
                    return;
                }

                term.TaxonomyContentItem = taxonomyContentItem;
                term.TaxonomyName = taxonomyContentItem.DisplayText;

                if (!taxonomyContentItem.TryGet<TaxonomyPart>(out var taxonomyPart))
                {
                    return;
                }

                // When a TermContentItemId is provided render the term and its child terms.
                var level = 0;
                IEnumerable<ContentItem> termItems = taxonomyPart.Terms;

                if (!string.IsNullOrEmpty(term.TermContentItemId))
                {
                    level = FindTerm((JsonArray)taxonomyContentItem.Content.TaxonomyPart.Terms, term.TermContentItemId, level, out var termContentItem);

                    if (termContentItem == null)
                    {
                        return;
                    }

                    termItems = [termContentItem];
                }

                if (termItems == null)
                {
                    return;
                }

                var differentiator = FormatName(term.TaxonomyName);

                if (!string.IsNullOrEmpty(differentiator))
                {
                    shape.Differentiator = differentiator;
                    shape.Classes.Add(("term-" + differentiator).HtmlClassify());
                }

                shape.Classes.Add(("term-" + taxonomyPart.TermContentType).HtmlClassify());
                shape.AddAlternates(TermAlternatesFactory.GetTermAlternates(differentiator, taxonomyPart.TermContentType));

                // The other levels are created when the parent term is displayed.
                AddTerms(shape, term, termItems, level);
            });

        builder.Describe("TermItem")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;
                var termItem = shape.GetModel<TermItemViewModel>();

                if (!termItem.TaxonomyContentItem.TryGet<TaxonomyPart>(out var taxonomyPart))
                {
                    return;
                }

                AddTerms(shape, termItem.Term, termItem.Terms, termItem.Level + 1);

                shape.AddAlternates(TermItemAlternatesFactory.GetTermItemAlternates(
                    taxonomyPart.TermContentType,
                    shape.Differentiator,
                    termItem.Level));
            });

        builder.Describe("TermContentItem")
            .OnDisplaying(context =>
            {
                var shape = context.Shape;
                var termItem = shape.GetModel<TermItemViewModel>();

                shape.AddAlternates(TermItemAlternatesFactory.GetTermContentItemAlternates(
                    termItem.TermContentItem.ContentType,
                    shape.Differentiator,
                    termItem.Level));
            });

        return ValueTask.CompletedTask;
    }

    private static void AddTerms(Shape parent, TermViewModel term, IEnumerable<ContentItem> terms, int level)
    {
        foreach (var termContentItem in terms)
        {
            parent.Add(new Shape("TermItem", new TermItemViewModel
            {
                Level = level,
                Term = term,
                TermContentItem = termContentItem,
                TaxonomyContentItem = term.TaxonomyContentItem,
                Terms = ((JsonObject)termContentItem.Content)["Terms"] is JsonArray childTerms
                    ? childTerms.ToObject<ContentItem[]>()
                    : [],
            })
            {
                Differentiator = parent.Differentiator,
            });
        }
    }

    private static int FindTerm(JsonArray termsArray, string termContentItemId, int level, out ContentItem contentItem)
    {
        foreach (var term in termsArray.Cast<JsonObject>())
        {
            var contentItemId = term["ContentItemId"]?.ToString();
            if (contentItemId == termContentItemId)
            {
                contentItem = term.ToObject<ContentItem>();
                return level;
            }

            if (term["Terms"] is JsonArray children)
            {
                level += 1;
                level = FindTerm(children, termContentItemId, level, out var foundContentItem);

                if (foundContentItem != null)
                {
                    contentItem = foundContentItem;
                    return level;
                }
            }
        }
        contentItem = null;

        return level;
    }

    /// <summary>
    /// Converts "foo-ba r" to "FooBaR".
    /// </summary>
    private static string FormatName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        name = name.Trim();
        var nextIsUpper = true;
        var result = new StringBuilder(name.Length);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];

            if (c == '-' || char.IsWhiteSpace(c))
            {
                nextIsUpper = true;
                continue;
            }

            if (nextIsUpper)
            {
                result.Append(char.ToUpperInvariant(c));
            }
            else
            {
                result.Append(c);
            }

            nextIsUpper = false;
        }

        return result.ToString();
    }
}
