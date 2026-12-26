using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentLocalization.Indexes;
using OrchardCore.Data.Migration;
using OrchardCore.Environment.Extensions.Features;
using OrchardCore.Environment.Shell;
using YesSql;

namespace OrchardCore.ContentLocalization.Handlers;

/// <summary>
/// Indexes the content items saved while the feature was disabled, as grouping by localization set needs a
/// <see cref="LocalizationSetIndex"/> record for every content item.
/// </summary>
/// <remarks>
/// When the feature is installed, or was disabled while the site was upgraded, its index table is only created by the
/// migrations that run after this event, and the migration indexes the existing content items instead.
/// </remarks>
internal sealed class LocalizationSetIndexFeatureEventHandler : FeatureEventHandler
{
    private const string FeatureId = "OrchardCore.ContentLocalization";

    private readonly IServiceProvider _serviceProvider;

    private bool _installed;

    public LocalizationSetIndexFeatureEventHandler(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public override Task InstalledAsync(IFeatureInfo feature)
    {
        if (feature.Id == FeatureId)
        {
            _installed = true;
        }

        return Task.CompletedTask;
    }

    public override async Task EnabledAsync(IFeatureInfo feature)
    {
        if (feature.Id != FeatureId || _installed)
        {
            return;
        }

        // The services are resolved lazily, as the handler is also created for the events of the other features.
        var featuresToUpdate = await _serviceProvider.GetRequiredService<IDataMigrationManager>().GetFeaturesThatNeedUpdateAsync();
        if (featuresToUpdate.Contains(FeatureId))
        {
            return;
        }

        var session = _serviceProvider.GetRequiredService<ISession>();
        await LocalizationSetIndexBackfill.RunAsync(await session.BeginTransactionAsync(), session.Store.Configuration);
    }
}