using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Workflows;
using OrchardCore.Localization;
using OrchardCore.Workflows.Abstractions.Models;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Helpers;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;

namespace OrchardCore.Contents.Workflows.Activities;

public abstract class ContentActivity : Activity
{
    protected readonly IStringLocalizer S;

    /// <summary>
    /// Gets the factory that translates the <see cref="LocalizationSource"/> descriptions of the activity.
    /// </summary>
    protected IStringLocalizerFactory LocalizerFactory { get; }

    protected ContentActivity(
        IContentManager contentManager,
        IWorkflowScriptEvaluator scriptEvaluator,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer localizer)
    {
        ContentManager = contentManager;
        ScriptEvaluator = scriptEvaluator;
        LocalizerFactory = localizerFactory;
        S = localizer;
    }

    protected IContentManager ContentManager { get; }

    protected IWorkflowScriptEvaluator ScriptEvaluator { get; }

    /// <summary>
    /// A <see cref="ContentEventContext"/> updated when executed inline from a <see cref="ContentEvent"/>.
    /// </summary>
    protected ContentEventContext InlineEvent { get; private set; } = new ContentEventContext();

    public static LocalizationSource CategoryName => ActivityCategoryLocalizationSources.Content;

    public override LocalizedString Category => LocalizerFactory.Localize(CategoryName);

    /// <summary>
    /// An expression that evaluates to an <see cref="IContent"/> item.
    /// </summary>
    public WorkflowExpression<IContent> Content
    {
        get => GetProperty(() => new WorkflowExpression<IContent>());
        set => SetProperty(value);
    }

    public override IEnumerable<Outcome> GetPossibleOutcomes(WorkflowExecutionContext workflowContext, ActivityContext activityContext)
    {
        return Outcome(LocalizerFactory.Localize(ActivityOutcomeLocalizationSources.Done));
    }

    public override Task OnInputReceivedAsync(WorkflowExecutionContext workflowContext, IDictionary<string, object> input)
    {
        if (input != null && input.TryGetValue(ContentEventConstants.ContentEventInputKey, out var contentEventObj))
        {
            InlineEvent = contentEventObj switch
            {
                ContentEventContext contentEvent => contentEvent,
                IDictionary<string, object> contentEventDict => JObject.FromObject(contentEventDict).ToObject<ContentEventContext>(),
                _ => throw new InvalidCastException($"Cannot convert {contentEventObj} to ContentEventContext"),
            };

            InlineEvent.IsStart = workflowContext.Status == WorkflowStatus.Starting;
        }

        return Task.CompletedTask;
    }

    public override ActivityExecutionResult Execute(WorkflowExecutionContext workflowContext, ActivityContext activityContext)
        => Outcome("Done");

    public override async Task OnWorkflowRestartingAsync(WorkflowExecutionContext workflowContext, CancellationToken cancellationToken = default)
    {
        ContentItem contentItem = null;

        if (workflowContext.Input.TryGetValue(ContentEventConstants.ContentEventInputKey, out var contentEvent))
        {
            if (contentEvent is not JsonObject jsonObject)
            {
                jsonObject = [];
                if (contentEvent is Dictionary<string, object> items)
                {
                    foreach (var item in items)
                    {
                        jsonObject[item.Key] = JsonSerializer.SerializeToNode(item.Value);
                    }
                }
            }

            var contentEventContext = jsonObject.ToObject<ContentEventContext>();

            if (contentEventContext?.ContentItemVersionId != null)
            {
                contentItem = await ContentManager.GetVersionAsync(contentEventContext.ContentItemVersionId);
            }
            if (contentItem == null && contentEventContext?.ContentItemId != null)
            {
                contentItem = await ContentManager.GetAsync(contentEventContext.ContentItemId);
            }
        }

        if (contentItem == null && workflowContext.Input.TryGetValue(ContentEventConstants.ContentItemInputKey, out var contentItemEvent))
        {
            if (contentItemEvent is not JsonObject jsonObject)
            {
                jsonObject = [];
                if (contentEvent is Dictionary<string, object> items)
                {
                    foreach (var item in items)
                    {
                        jsonObject[item.Key] = JsonSerializer.SerializeToNode(item.Value);
                    }
                }
            }

            var existingContentItem = jsonObject.ToObject<ContentItem>();

            if (existingContentItem?.ContentItemId != null)
            {
                contentItem = await ContentManager.GetAsync(existingContentItem.ContentItemId);
            }
        }

        if (contentItem != null)
        {
            workflowContext.Input[ContentEventConstants.ContentItemInputKey] = contentItem;
        }
    }

    protected virtual async Task<IContent> GetContentAsync(WorkflowExecutionContext workflowContext)
    {
        IContent content;

        // Try to evaluate a content item from the Content expression, if provided.
        if (!string.IsNullOrWhiteSpace(Content.Expression))
        {
            var expression = new WorkflowExpression<object> { Expression = Content.Expression };
            var result = await ScriptEvaluator.EvaluateAsync(expression, workflowContext);

            if (result is ContentItem contentItem)
            {
                content = contentItem;
            }
            else if (result is string contentItemId)
            {
                content = new ContentItemIdExpressionResult(contentItemId);
            }
            else
            {
                // Try to map the result to a content item.
                var json = JConvert.SerializeObject(result);
                content = JConvert.DeserializeObject<ContentItem>(json);
            }
        }
        else
        {
            // If no expression was provided, see if the content item was provided as an input or as a property.
            content = workflowContext.Input.GetValue<IContent>(ContentEventConstants.ContentItemInputKey)
                ?? workflowContext.Properties.GetValue<IContent>(ContentEventConstants.ContentItemInputKey);
        }

        if (content?.ContentItem?.ContentItemId != null)
        {
            return content;
        }

        return null;
    }

    protected virtual async Task<string> GetContentItemIdAsync(WorkflowExecutionContext workflowContext)
    {
        // Try to evaluate a content item id from the Content expression, if provided.
        if (!string.IsNullOrWhiteSpace(Content.Expression))
        {
            var expression = new WorkflowExpression<object> { Expression = Content.Expression };
            var contentItemIdResult = await ScriptEvaluator.EvaluateAsync(expression, workflowContext);

            if (contentItemIdResult is string contentItemId)
            {
                return contentItemId;
            }
        }

        return null;
    }

    protected class ContentItemIdExpressionResult : IContent
    {
        public ContentItemIdExpressionResult(string contentItemId)
        {
            ContentItem = new ContentItem() { ContentItemId = contentItemId };
        }

        public ContentItem ContentItem { get; }
    }
}
