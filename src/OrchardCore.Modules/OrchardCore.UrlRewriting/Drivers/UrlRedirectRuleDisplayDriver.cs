using Microsoft.Extensions.Localization;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Entities;
using OrchardCore.Mvc.ModelBinding;
using OrchardCore.UrlRewriting.Models;
using OrchardCore.UrlRewriting.Services;
using OrchardCore.UrlRewriting.ViewModels;

namespace OrchardCore.UrlRewriting.Drivers;

public sealed class UrlRedirectRuleDisplayDriver : DisplayDriver<RewriteRule>
{
    internal readonly IStringLocalizer S;

    public UrlRedirectRuleDisplayDriver(IStringLocalizer<UrlRedirectRuleDisplayDriver> stringLocalizer)
    {
        S = stringLocalizer;
    }

    public override IDisplayResult Edit(RewriteRule rule, BuildEditorContext context)
    {
        if (rule.Source != UrlRedirectRuleSource.SourceName)
        {
            return null;
        }

        return Initialize<UrlRedirectRuleViewModel>("UrlRedirectRule_Edit", model =>
        {
            var metadata = rule.GetOrCreate<UrlRedirectSourceMetadata>();

            model.Pattern = metadata.Pattern;
            model.SubstitutionPattern = metadata.SubstitutionPattern;
            model.IsCaseInsensitive = metadata.IsCaseInsensitive;
            model.QueryStringPolicy = metadata.QueryStringPolicy;
            model.RedirectType = Enum.IsDefined<RedirectType>(metadata.RedirectType)
            ? metadata.RedirectType
            : RedirectType.Found;

            model.QueryStringPolicies =
            [
                new(S["Append query string from original request"], nameof(QueryStringPolicy.Append)),
                new(S["Exclude query string from original request"], nameof(QueryStringPolicy.Drop)),
            ];
            model.RedirectTypes =
            [
                new(S["Found (302)"], nameof(RedirectType.Found)),
                new(S["Moved permanently (301)"], nameof(RedirectType.MovedPermanently)),
                new(S["Temporary redirect (307)"], nameof(RedirectType.TemporaryRedirect)),
                new(S["Permanent redirect (308)"], nameof(RedirectType.PermanentRedirect)),
            ];
        }).Location(l => l.Zone("Content", "5").Card(UrlRewritingLocalizationSources.Redirect, "20"));
    }

    public override async Task<IDisplayResult> UpdateAsync(RewriteRule rule, UpdateEditorContext context)
    {
        if (rule.Source != UrlRedirectRuleSource.SourceName)
        {
            return null;
        }

        var model = new UrlRedirectRuleViewModel();

        await context.Updater.TryUpdateModelAsync(model, Prefix,
            m => m.Pattern,
            m => m.SubstitutionPattern,
            m => m.IsCaseInsensitive,
            m => m.QueryStringPolicy,
            m => m.RedirectType);

        if (string.IsNullOrWhiteSpace(model.Pattern))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.Pattern), S["The match URL pattern is required."]);
        }
        else if (!PatternHelper.IsValidMatchPattern(model.Pattern))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.Pattern), S["A valid match URL pattern is required."]);
        }

        if (string.IsNullOrWhiteSpace(model.SubstitutionPattern))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.SubstitutionPattern), S["The substitution URL pattern is required."]);
        }
        else if (!PatternHelper.IsValidSubstitutionPattern(model.SubstitutionPattern))
        {
            context.Updater.ModelState.AddModelError(Prefix, nameof(model.SubstitutionPattern), S["A valid substitution URL pattern is required."]);
        }

        rule.Put(new UrlRedirectSourceMetadata()
        {
            Pattern = model.Pattern?.Trim(),
            SubstitutionPattern = model.SubstitutionPattern?.Trim(),
            IsCaseInsensitive = model.IsCaseInsensitive,
            QueryStringPolicy = model.QueryStringPolicy,
            RedirectType = model.RedirectType,
        });

        return Edit(rule, context);
    }
}
