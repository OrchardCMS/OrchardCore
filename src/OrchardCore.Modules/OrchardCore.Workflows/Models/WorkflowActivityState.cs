using OrchardCore.Data.Documents;

namespace OrchardCore.Workflows.Models;

/// <summary>
/// Volatile cache version stamp for enabled workflow type start activities.
/// </summary>
public sealed class WorkflowTypeStartActivitiesState : Document;

/// <summary>
/// Volatile cache version stamp for blocking activities of halted workflow instances.
/// </summary>
public sealed class WorkflowBlockingActivitiesState : Document;
