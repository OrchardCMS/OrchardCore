using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using OrchardCore.Localization.Data;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;
using OrchardCore.Workflows.UserTasks.Activities;
using OrchardCore.Workflows.UserTasks.Services;

namespace OrchardCore.Tests.Workflows.UserTasks;

public class UserTaskEventLocalizationTests
{
    [Fact]
    public void GetPossibleOutcomes_WithDataTranslation_KeepsTheActionAsNameAndTranslatesTheDisplayName()
    {
        var activity = CreateActivity(new TranslatingDataLocalizer(new Dictionary<string, string> { ["Approve"] = "Approuver" }));
        activity.Actions = ["Approve", "Reject"];

        var outcomes = activity.GetPossibleOutcomes(null, null).ToArray();

        Assert.Equal(["Approve", "Reject"], outcomes.Select(outcome => outcome.Name));
        Assert.Equal(["Approuver", "Reject"], outcomes.Select(outcome => outcome.DisplayName.Value));
    }

    [Fact]
    public void GetActionDisplayText_WithMarkupInTheAction_ReturnsTheTextUnchanged()
    {
        var displayText = UserTaskEvent.GetActionDisplayText(NullDataLocalizer.Instance, "<script>alert(1)</script>");

        Assert.Equal("<script>alert(1)</script>", displayText);
    }

    [Fact]
    public void GetActionDisplayText_WithDataTranslation_UsesTheUserTaskActionsContext()
    {
        var dataLocalizer = new TranslatingDataLocalizer(new Dictionary<string, string> { ["Approve"] = "Approuver" });

        Assert.Equal("Approuver", UserTaskEvent.GetActionDisplayText(dataLocalizer, "Approve"));
        Assert.Equal([UserTaskEvent.ActionsDataLocalizationContext], dataLocalizer.Contexts.Distinct());
    }

    [Fact]
    public async Task GetDescriptorsAsync_WithUserTaskEvents_ReturnsEachActionOnce()
    {
        var workflowTypes = new[]
        {
            CreateWorkflowType(CreateRecord(nameof(UserTaskEvent), "Approve", "Reject"), CreateRecord("NotifyTask")),
            CreateWorkflowType(CreateRecord(nameof(UserTaskEvent), "Approve", " ", "Archive")),
        };

        var workflowTypeStore = new Mock<IWorkflowTypeStore>();
        workflowTypeStore.Setup(store => store.ListAsync()).ReturnsAsync(workflowTypes);

        var activityLibrary = new Mock<IActivityLibrary>();
        activityLibrary.Setup(library => library.InstantiateActivity(nameof(UserTaskEvent))).Returns(() => CreateActivity(NullDataLocalizer.Instance));

        var provider = new UserTaskActionsLocalizationDataProvider(workflowTypeStore.Object, activityLibrary.Object);

        var descriptors = (await provider.GetDescriptorsAsync()).ToArray();

        Assert.Equal(["Approve", "Reject", "Archive"], descriptors.Select(descriptor => descriptor.Name));
        Assert.All(descriptors, descriptor => Assert.Equal(UserTaskEvent.ActionsDataLocalizationContext, descriptor.Context));
    }

    private static UserTaskEvent CreateActivity(IDataLocalizer dataLocalizer)
    {
        return new UserTaskEvent(Mock.Of<IStringLocalizerFactory>(), Mock.Of<IStringLocalizer<UserTaskEvent>>(), dataLocalizer);
    }

    private static WorkflowType CreateWorkflowType(params ActivityRecord[] activities)
    {
        return new WorkflowType
        {
            Activities = [.. activities],
        };
    }

    private static ActivityRecord CreateRecord(string name, params string[] actions)
    {
        var properties = new JsonObject();

        if (actions.Length > 0)
        {
            properties[nameof(UserTaskEvent.Actions)] = new JsonArray([.. actions.Select(action => (JsonNode)action)]);
        }

        return new ActivityRecord
        {
            ActivityId = Guid.NewGuid().ToString("n"),
            Name = name,
            Properties = properties,
        };
    }

    private sealed class TranslatingDataLocalizer : IDataLocalizer
    {
        private readonly Dictionary<string, string> _translations;

        public TranslatingDataLocalizer(Dictionary<string, string> translations)
        {
            _translations = translations;
        }

        public List<string> Contexts { get; } = [];

        public DataLocalizedString this[string name, string context]
        {
            get
            {
                Contexts.Add(context);

                return _translations.TryGetValue(name, out var value)
                    ? new DataLocalizedString(context, name, value)
                    : new DataLocalizedString(context, name, name, resourceNotFound: true);
            }
        }

        public DataLocalizedString this[string name, string context, params object[] arguments] => this[name, context];

        public IEnumerable<DataLocalizedString> GetAllStrings(string context, bool includeParentCultures)
        {
            return [];
        }
    }
}
