using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.ContentManagement;
using OrchardCore.Contents;
using OrchardCore.Entities;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Indexing;
using OrchardCore.Indexing.Core;
using OrchardCore.Queries;
using OrchardCore.Lucene.Models;

namespace OrchardCore.Lucene.Controllers;

[Route("api/lucene")]
[ApiController]
[Authorize(AuthenticationSchemes = "Api")]
[IgnoreAntiforgeryToken]
[AllowAnonymous]
public sealed class LuceneApiController : ControllerBase
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IQueryManager _queryManager;
    private readonly IIndexProfileStore _indexProfileStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="LuceneApiController"/> class.
    /// </summary>
    /// <remarks>
    /// Kept for compatibility with 3.0.1. The missing services are resolved from the current shell scope.
    /// </remarks>
    public LuceneApiController(
        IAuthorizationService authorizationService,
        IQueryManager queryManager)
        : this(
            authorizationService,
            queryManager,
            ShellScope.Services?.GetRequiredService<IIndexProfileStore>())
    {
    }

    [ActivatorUtilitiesConstructor]
    public LuceneApiController(
        IAuthorizationService authorizationService,
        IQueryManager queryManager,
        IIndexProfileStore indexProfileStore)
    {
        _authorizationService = authorizationService;
        _queryManager = queryManager;
        _indexProfileStore = indexProfileStore;
    }

    [HttpGet]
    [Route("content")]
    public async Task<IActionResult> Content([FromQuery] LuceneQueryModel queryModel)
    {
        if (!await _authorizationService.AuthorizeAsync(User, LuceneSearchPermissions.QueryLuceneApi))
        {
            return this.ChallengeOrForbid("Api");
        }

        var indexResult = await AuthorizeIndexAsync(queryModel.IndexName, "Api");

        if (indexResult is not null)
        {
            return indexResult;
        }

        var result = await LuceneQueryApiAsync(queryModel, returnContentItems: true);

        result.Items = await FilterAuthorizedContentItemsAsync(result.Items);

        return new ObjectResult(result);
    }

    [HttpPost]
    [Route("content")]
    public async Task<IActionResult> ContentPost(LuceneQueryModel queryModel)
    {
        if (!await _authorizationService.AuthorizeAsync(User, LuceneSearchPermissions.QueryLuceneApi))
        {
            return this.ChallengeOrForbid();
        }

        var indexResult = await AuthorizeIndexAsync(queryModel.IndexName);

        if (indexResult is not null)
        {
            return indexResult;
        }

        var result = await LuceneQueryApiAsync(queryModel, returnContentItems: true);

        result.Items = await FilterAuthorizedContentItemsAsync(result.Items);

        return new ObjectResult(result);
    }

    [HttpGet]
    [Route("documents")]
    public async Task<IActionResult> Documents([FromQuery] LuceneQueryModel queryModel)
    {
        if (!await _authorizationService.AuthorizeAsync(User, LuceneSearchPermissions.QueryLuceneApi))
        {
            return this.ChallengeOrForbid();
        }

        var indexResult = await AuthorizeIndexAsync(queryModel.IndexName);

        if (indexResult is not null)
        {
            return indexResult;
        }

        var result = await LuceneQueryApiAsync(queryModel);

        return new ObjectResult(result);
    }

    [HttpPost]
    [Route("documents")]
    public async Task<IActionResult> DocumentsPost(LuceneQueryModel queryModel)
    {
        if (!await _authorizationService.AuthorizeAsync(User, LuceneSearchPermissions.QueryLuceneApi))
        {
            return this.ChallengeOrForbid("Api");
        }

        var indexResult = await AuthorizeIndexAsync(queryModel.IndexName, "Api");

        if (indexResult is not null)
        {
            return indexResult;
        }

        var result = await LuceneQueryApiAsync(queryModel);

        return new ObjectResult(result);
    }

    private async Task<IQueryResults> LuceneQueryApiAsync(LuceneQueryModel queryModel, bool returnContentItems = false)
    {
        var luceneQuery = await _queryManager.NewAsync(LuceneQuerySource.SourceName);
        luceneQuery.ReturnContentItems = returnContentItems;

        luceneQuery.Put(new LuceneQueryMetadata()
        {
            Index = queryModel.IndexName,
            Template = queryModel.Query,
        });

        var queryParameters = queryModel.Parameters != null
            ? JConvert.DeserializeObject<Dictionary<string, object>>(queryModel.Parameters)
            : [];

        return await _queryManager.ExecuteQueryAsync(luceneQuery, queryParameters);
    }

    private async Task<IActionResult> AuthorizeIndexAsync(string indexName, params string[] authenticationSchemes)
    {
        var indexProfile = !string.IsNullOrEmpty(indexName)
            ? await _indexProfileStore.FindByNameAsync(indexName)
            : null;

        if (indexProfile is null || indexProfile.ProviderName != LuceneConstants.ProviderName)
        {
            return NotFound();
        }

        if (!await _authorizationService.AuthorizeAsync(User, IndexingPermissions.QuerySearchIndex, indexProfile))
        {
            return this.ChallengeOrForbid(authenticationSchemes);
        }

        return null;
    }

    private async Task<List<object>> FilterAuthorizedContentItemsAsync(IEnumerable<object> items)
    {
        var authorizedItems = new List<object>();

        if (items is null)
        {
            return authorizedItems;
        }

        foreach (var item in items)
        {
            if (item is not ContentItem contentItem)
            {
                continue;
            }

            if (!await _authorizationService.AuthorizeAsync(User, CommonPermissions.ViewContent, contentItem))
            {
                continue;
            }

            // A version which isn't published can only be returned to users allowed to preview it.
            if (!contentItem.Published && !await _authorizationService.AuthorizeAsync(User, CommonPermissions.PreviewContent, contentItem))
            {
                continue;
            }

            authorizedItems.Add(contentItem);
        }

        return authorizedItems;
    }
}
