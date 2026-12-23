using Fluid;
using Fluid.Values;
using OrchardCore.ContentManagement.Display;
using OrchardCore.DisplayManagement;
using OrchardCore.Shortcodes.Services;
using Shortcodes;

namespace OrchardCore.Liquid.Filters;

public class ShortcodeFilter : ILiquidFilter
{
    private readonly IShortcodeService _shortcodeService;

    public ShortcodeFilter(IShortcodeService shortcodeService)
    {
        _shortcodeService = shortcodeService;
    }

    public async ValueTask<FluidValue> ProcessAsync(FluidValue input, FilterArguments arguments, LiquidTemplateContext context)
    {
        var shortcodeContext = new Context
        {
            // Retrieve the 'ContentItem' from the ambient liquid scope.
            ["ContentItem"] = (context.GetValue("Model").ToObjectValue(context) as Shape)?.GetContentItem(),
        };

        return StringValue.Create(await _shortcodeService.ProcessAsync(input.ToStringValue(context), shortcodeContext));
    }
}
