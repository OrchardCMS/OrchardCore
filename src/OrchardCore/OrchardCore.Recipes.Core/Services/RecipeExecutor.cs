using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Modules;
using OrchardCore.Recipes.Events;
using OrchardCore.Recipes.Models;
using OrchardCore.Scripting;
using OrchardCore.Telemetry;

namespace OrchardCore.Recipes.Services;

public class RecipeExecutor : IRecipeExecutor
{
    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;
    private readonly IEnumerable<IRecipeEventHandler> _recipeEventHandlers;
    private readonly ILogger _logger;
    private readonly Dictionary<string, List<IGlobalMethodProvider>> _methodProviders = [];

    protected readonly IStringLocalizer S;

    public RecipeExecutor(
        IShellHost shellHost,
        ShellSettings shellSettings,
        IEnumerable<IRecipeEventHandler> recipeEventHandlers,
        ILogger<RecipeExecutor> logger,
        IStringLocalizer<RecipeExecutor> stringLocalizer)
    {
        _shellHost = shellHost;
        _shellSettings = shellSettings;
        _recipeEventHandlers = recipeEventHandlers;
        _logger = logger;
        S = stringLocalizer;
    }

    public async Task<string> ExecuteAsync(string executionId, RecipeDescriptor recipeDescriptor, IDictionary<string, object> environment, CancellationToken cancellationToken)
    {
        using var activity = OrchardCoreTelemetry.ActivitySource.StartActivity(GetActivityName("Execute recipe", recipeDescriptor.Name));
        activity?.SetTag(OrchardCoreTelemetryConstants.Attributes.TenantName, _shellSettings.Name);
        activity?.SetTag(OrchardCoreTelemetryConstants.Attributes.RecipeName, recipeDescriptor.Name);

        await _recipeEventHandlers.InvokeAsync((handler, executionId, recipeDescriptor) => handler.RecipeExecutingAsync(executionId, recipeDescriptor), executionId, recipeDescriptor, _logger);

        try
        {
            var methodProviders = new List<IGlobalMethodProvider>();
            _methodProviders.Add(executionId, methodProviders);

            methodProviders.Add(new ParametersMethodProvider(environment));
            methodProviders.Add(new ConfigurationMethodProvider(_shellSettings.ShellConfiguration));

            var result = new RecipeResult { ExecutionId = executionId };

            await using (var stream = recipeDescriptor.RecipeFileInfo.CreateReadStream())
            {
                using var doc = await JsonDocument.ParseAsync(stream, JOptions.Document, cancellationToken);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    throw new FormatException($"Top-level JSON element must be an object. Instead, '{doc.RootElement.ValueKind}' was found.");
                }

                var recipeName = ResolveRecipeName(recipeDescriptor, doc.RootElement);

                foreach (var property in doc.RootElement.EnumerateObject())
                {
                    if (property.Name == "variables")
                    {
                        var variables = JsonObject.Create(property.Value);
                        methodProviders.Add(new VariablesMethodProvider(variables, methodProviders));
                    }

                    // Go to Steps, then iterate.
                    if (property.Name == "steps" && property.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var step in property.Value.EnumerateArray())
                        {
                            var child = JsonObject.Create(step);

                            var recipeStep = new RecipeExecutionContext
                            {
                                Name = child.Value<string>("name"),
                                Step = child,
                                ExecutionId = executionId,
                                Environment = environment,
                                RecipeDescriptor = recipeDescriptor,
                            };

                            if (cancellationToken.IsCancellationRequested)
                            {
                                _logger.LogError("Recipe interrupted by cancellation token.");
                                return null;
                            }

                            var stepResult = new RecipeStepResult { StepName = recipeStep.Name };
                            result.Steps.Add(stepResult);

                            ExceptionDispatchInfo capturedException = null;
                            try
                            {
                                await ExecuteStepAsync(recipeStep, recipeName, cancellationToken);

                                if (recipeStep.Errors.Count > 0)
                                {
                                    stepResult.IsSuccessful = false;
                                    stepResult.Errors = recipeStep.Errors.ToArray();
                                }
                                else
                                {
                                    stepResult.IsSuccessful = true;
                                }
                            }
                            catch (Exception e)
                            {
                                stepResult.IsSuccessful = false;
                                stepResult.Errors = [S["An unexpected error occurred while executing the '{0}' step.", stepResult.StepName]];

                                // Because we can't do some async processing the in catch or finally
                                // blocks, we store the exception to throw it later.

                                capturedException = ExceptionDispatchInfo.Capture(new RecipeExecutionException(e, stepResult));
                            }

                            stepResult.IsCompleted = true;

                            capturedException?.Throw();

                            if (!stepResult.IsSuccessful)
                            {
                                throw new RecipeExecutionException(stepResult);
                            }

                            if (recipeStep.InnerRecipes != null)
                            {
                                foreach (var descriptor in recipeStep.InnerRecipes)
                                {
                                    var innerExecutionId = Guid.NewGuid().ToString();
                                    descriptor.RequireNewScope = recipeDescriptor.RequireNewScope;
                                    await ExecuteAsync(innerExecutionId, descriptor, environment, cancellationToken);
                                }
                            }
                        }
                    }
                }
            }

            await _recipeEventHandlers.InvokeAsync((handler, executionId, recipeDescriptor) => handler.RecipeExecutedAsync(executionId, recipeDescriptor), executionId, recipeDescriptor, _logger);

            return executionId;
        }
        catch (Exception ex)
        {
            OrchardCoreTelemetry.RecordException(activity, ex);

            await _recipeEventHandlers.InvokeAsync((handler, executionId, recipeDescriptor) => handler.ExecutionFailedAsync(executionId, recipeDescriptor), executionId, recipeDescriptor, _logger);

            throw;
        }
        finally
        {
            _methodProviders.Remove(executionId);
        }
    }

    private async Task ExecuteStepAsync(RecipeExecutionContext recipeStep, string recipeName, CancellationToken cancellationToken)
    {
        using var activity = OrchardCoreTelemetry.ActivitySource.StartActivity(GetActivityName("Execute recipe step", recipeStep.Name));
        activity?.SetTag(OrchardCoreTelemetryConstants.Attributes.TenantName, _shellSettings.Name);
        activity?.SetTag(OrchardCoreTelemetryConstants.Attributes.RecipeName, recipeStep.RecipeDescriptor.Name);
        activity?.SetTag(OrchardCoreTelemetryConstants.Attributes.RecipeStepName, recipeStep.Name);

        try
        {
            await ExecuteStepInternalAsync(recipeStep, recipeName, cancellationToken);
        }
        catch (Exception ex)
        {
            OrchardCoreTelemetry.RecordException(activity, ex);

            throw;
        }

        if (recipeStep.Errors.Count > 0)
        {
            // The errors of a step make the recipe fail with this exception once the step is completed.
            activity?.SetStatus(ActivityStatusCode.Error, string.Join(' ', recipeStep.Errors));
            activity?.SetTag(OrchardCoreTelemetryConstants.Attributes.ErrorType, typeof(RecipeExecutionException).FullName);
        }
    }

    private async Task ExecuteStepInternalAsync(RecipeExecutionContext recipeStep, string recipeName, CancellationToken cancellationToken)
    {
        var shellScope = recipeStep.RecipeDescriptor.RequireNewScope
            ? await _shellHost.GetScopeAsync(_shellSettings)
            : ShellScope.Current;

        await shellScope.UsingAsync(async scope =>
        {
            var recipeStepHandlers = scope.ServiceProvider.GetServices<IRecipeStepHandler>();
            var scriptingManager = scope.ServiceProvider.GetRequiredService<IScriptingManager>();

            // Substitutes the script elements by their actual values.
            await EvaluateJsonTreeAsync(scriptingManager, recipeStep, recipeStep.Step, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Executing recipe step '{RecipeName}'.", recipeStep.Name);
            }

            await _recipeEventHandlers.InvokeAsync((handler, recipeStep) => handler.RecipeStepExecutingAsync(recipeStep), recipeStep, _logger);

            foreach (var recipeStepHandler in recipeStepHandlers)
            {
                await recipeStepHandler.ExecuteAsync(recipeStep);
            }

            // A handler that does not target this step returns without marking it handled. The step is skipped
            // and the recipe still succeeds; the warning is the signal that nothing processed it.
            if (!recipeStep.IsHandled && _logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("No recipe step handler processed the '{StepName}' step of recipe '{RecipeName}'. The step was skipped.", recipeStep.Name, recipeName);
            }

            await _recipeEventHandlers.InvokeAsync((handler, recipeStep) => handler.RecipeStepExecutedAsync(recipeStep), recipeStep, _logger);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Finished executing recipe step '{RecipeName}'.", recipeStep.Name);
            }
        });
    }

    private static string GetActivityName(string operation, string name)
    {
        return string.IsNullOrEmpty(name) ? operation : $"{operation} {name}";
    }

    /// <summary>
    /// Resolves the recipe name written in the unhandled-step warning.
    /// </summary>
    /// <remarks>
    /// A recipe run from the admin has its name on the descriptor. A deployment import builds the descriptor
    /// without one, and the name is the <c>name</c> property of the recipe file. The file name is the last resort.
    /// </remarks>
    private static string ResolveRecipeName(RecipeDescriptor recipeDescriptor, JsonElement root)
    {
        if (!string.IsNullOrWhiteSpace(recipeDescriptor.Name))
        {
            return recipeDescriptor.Name;
        }

        if (root.TryGetProperty("name", out var nameProperty)
            && nameProperty.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(nameProperty.GetString()))
        {
            return nameProperty.GetString();
        }

        if (!string.IsNullOrWhiteSpace(recipeDescriptor.RecipeFileInfo?.Name))
        {
            return recipeDescriptor.RecipeFileInfo.Name;
        }

        return string.Empty;
    }

    /// <summary>
    /// Traverse all the nodes of the json document and replaces their value if they are scripted.
    /// </summary>
    private async Task<JsonNode> EvaluateJsonTreeAsync(IScriptingManager scriptingManager, RecipeExecutionContext context, JsonNode node, CancellationToken cancellationToken)
    {
        if (node is null)
        {
            return null;
        }

        switch (node.GetValueKind())
        {
            case JsonValueKind.Array:
                var array = node.AsArray();
                for (var i = 0; i < array.Count; i++)
                {
                    var item = await EvaluateJsonTreeAsync(scriptingManager, context, array[i], cancellationToken);
                    if (item is JsonValue && item != array[i])
                    {
                        array[i] = item;
                    }
                }

                break;

            case JsonValueKind.Object:
                var properties = node.AsObject();
                foreach (var property in properties.ToArray())
                {
                    var newProperty = await EvaluateJsonTreeAsync(scriptingManager, context, property.Value, cancellationToken);
                    if (newProperty is JsonValue && newProperty != property.Value)
                    {
                        properties[property.Key] = newProperty;
                    }
                }

                break;

            case JsonValueKind.String:
                const char scriptSeparator = ':';
                var value = node.Value<string>();

                // Evaluate the expression while the result is another expression.
                while (value.StartsWith('[') && value.EndsWith(']'))
                {
                    var scriptSeparatorIndex = value.IndexOf(scriptSeparator);

                    // Only remove brackets if this is a valid script expression, e.g. '[js:xxx]', or '[file:xxx]'.
                    if (!(scriptSeparatorIndex > -1 && value[1..scriptSeparatorIndex].All(char.IsLetter)))
                    {
                        break;
                    }

                    value = value.Trim('[', ']');

                    value = (await scriptingManager.EvaluateAsync(
                        value,
                        context.RecipeDescriptor.FileProvider,
                        context.RecipeDescriptor.BasePath,
                        _methodProviders[context.ExecutionId],
                        cancellationToken)
                        ?? string.Empty).ToString();
                }

                node = JsonValue.Create<string>(value);

                break;
        }

        return node;
    }
}
