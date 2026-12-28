using OrchardCore.Indexing.Models;
using OrchardCore.Infrastructure.Entities;
using OrchardCore.Localization;
using OrchardCore.Lucene;
using OrchardCore.Lucene.Core.Handlers;

namespace OrchardCore.Tests.Modules.OrchardCore.Lucene;

public sealed class LuceneIndexProfileHandlerTests
{
    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("...")]
    [InlineData(". .")]
    public async Task ValidatingAsync_DotOnlyIndexName_Fails(string indexName)
    {
        var context = await ValidateAsync(new IndexProfile
        {
            ProviderName = LuceneConstants.ProviderName,
            IndexName = indexName,
            IndexFullName = indexName,
        });

        Assert.False(context.Result.Succeeded);
        Assert.Contains(context.Result.Errors, error => error.MemberNames.Contains(nameof(IndexProfile.IndexName)));
    }

    [Theory]
    [InlineData("index")]
    [InlineData("my.index")]
    public async Task ValidatingAsync_ValidIndexName_Succeeds(string indexName)
    {
        var context = await ValidateAsync(new IndexProfile
        {
            ProviderName = LuceneConstants.ProviderName,
            IndexName = indexName,
            IndexFullName = indexName,
        });

        Assert.True(context.Result.Succeeded);
    }

    [Fact]
    public async Task ValidatingAsync_OtherProvider_IsIgnored()
    {
        var context = await ValidateAsync(new IndexProfile
        {
            ProviderName = "Other",
            IndexName = "..",
            IndexFullName = "..",
        });

        Assert.True(context.Result.Succeeded);
    }

    private static async Task<ValidatingContext<IndexProfile>> ValidateAsync(IndexProfile index)
    {
        var handler = new LuceneIndexProfileHandler(
            new StringLocalizer<LuceneIndexProfileHandler>(new NullStringLocalizerFactory()));

        var context = new ValidatingContext<IndexProfile>(index);

        await handler.ValidatingAsync(context);

        return context;
    }
}
