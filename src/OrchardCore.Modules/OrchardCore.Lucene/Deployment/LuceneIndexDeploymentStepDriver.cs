using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.Indexing;
using OrchardCore.Lucene.ViewModels;

namespace OrchardCore.Lucene.Deployment;

public sealed class LuceneIndexDeploymentStepDriver : DisplayDriver<DeploymentStep, LuceneIndexDeploymentStep>
{
    private readonly IIndexProfileStore _indexStore;

    public LuceneIndexDeploymentStepDriver(IIndexProfileStore indexStore)
    {
        _indexStore = indexStore;
    }

    public override Task<IDisplayResult> DisplayAsync(LuceneIndexDeploymentStep step, BuildDisplayContext context)
    {
        return
            CombineAsync(
                View("LuceneIndexDeploymentStep_Fields_Summary", step)
                    .Location(OrchardCoreConstants.DisplayType.Summary, "Content"),
                View("LuceneIndexDeploymentStep_Fields_Thumbnail", step)
                    .Location("Thumbnail", "Content")
            );
    }

    public override IDisplayResult Edit(LuceneIndexDeploymentStep step, BuildEditorContext context)
    {
        return Initialize<LuceneIndexDeploymentStepViewModel>("LuceneIndexDeploymentStep_Fields_Edit", async model =>
        {
            model.IncludeAll = step.IncludeAll;
            model.IndexNames = step.IndexNames;
            model.AllIndexNames = (await _indexStore.GetByProviderAsync(LuceneConstants.ProviderName)).Select(x => x.IndexName).ToArray();
        }).Location(l => l.Zone("Content").Card(LuceneLocalizationSources.Indexes, "10"));
    }

    public override async Task<IDisplayResult> UpdateAsync(LuceneIndexDeploymentStep step, UpdateEditorContext context)
    {
        step.IndexNames = [];

        await context.Updater.TryUpdateModelAsync(step,
                                          Prefix,
                                          x => x.IndexNames,
                                          x => x.IncludeAll);

        // don't have the selected option if include all
        step.IndexNames = DeploymentSelection.Normalize(step.IncludeAll, step.IndexNames);

        return Edit(step, context);
    }
}
