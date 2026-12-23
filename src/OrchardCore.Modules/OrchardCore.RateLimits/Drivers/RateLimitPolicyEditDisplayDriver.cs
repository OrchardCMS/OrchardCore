using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Localization;
using OrchardCore.RateLimits.ViewModels;

namespace OrchardCore.RateLimits.Drivers;

/// <summary>
/// Builds the editor of a rate limit policy, whose fields are grouped in cards by their placement.
/// </summary>
internal sealed class RateLimitPolicyEditDisplayDriver : DisplayDriver<RateLimitPolicyEditViewModel>
{
    public override IDisplayResult Edit(RateLimitPolicyEditViewModel model, BuildEditorContext context)
    {
        var results = new List<IDisplayResult>
        {
            View("RateLimitPolicyGeneral_Edit", model)
                .Location(l => l.Zone("Content", "1").Card(CommonLocalizationSources.General, "10")),
            View("RateLimitPolicyTarget_Edit", model)
                .Location(l => l.Zone("Content", "2").Card(RateLimitsLocalizationSources.Target, "20")),
        };

        // The limiters are added to a policy once it is created.
        if (!context.IsNew)
        {
            results.Add(View("RateLimitPolicyLimiters_Edit", model)
                .Location(l => l.Zone("Content", "3").Card(RateLimitsLocalizationSources.Limiters, "30")));
        }

        return Combine(results);
    }

    public override async Task<IDisplayResult> UpdateAsync(RateLimitPolicyEditViewModel model, UpdateEditorContext context)
    {
        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Name,
            m => m.Description,
            m => m.IsEnabled,
            m => m.Scope,
            m => m.Path,
            m => m.GroupName);

        return Edit(model, context);
    }

    // The fields keep the names the page posts, which the controller validates and the scripts of the page select.
    protected override void BuildPrefix(RateLimitPolicyEditViewModel model, string htmlFieldPrefix)
    {
        Prefix = htmlFieldPrefix ?? string.Empty;
    }
}
