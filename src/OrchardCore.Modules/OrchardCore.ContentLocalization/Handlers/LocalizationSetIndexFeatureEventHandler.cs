using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentLocalization.Indexes;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using YesSql;

namespace OrchardCore.ContentLocalization.Handlers;

/// <summary>
/// Indexes the content items saved while the feature was disabled, as grouping by localization set needs a
/// <see cref="LocalizationSetIndex"/> record for every content item.
/// </summary>
/// <remarks>
/// When the feature is installed, its index table is only created by the migrations that run after this event, and
/// the migration indexes the existing content items instead.
/// </remarks>
internal sealed class LocalizationSetIndexFeatureEventHandler : FeatureEventHandler
{
    private const string FeatureId = "OrchardCore.ContentLocalization";

    private bool _installed;

    public override Task InstalledAsync(IFeatureInfo feature)
    {
        if (feature.Id == FeatureId)
        {
            _installed = true;
        }

        return Task.CompletedTask;
    }

    public override Task EnabledAsync(IFeatureInfo feature)
    {
        if (feature.Id != FeatureId || _installed)
        {
            return Task.CompletedTask;
        }

        return LocalizationSetIndexBackfill.RunAsync(ShellScope.Services.GetRequiredService<ISession>());
    }
}