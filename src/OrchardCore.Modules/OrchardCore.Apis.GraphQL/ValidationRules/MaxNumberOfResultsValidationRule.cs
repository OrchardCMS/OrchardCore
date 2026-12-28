using GraphQL.Execution;
using GraphQL.Validation;
using GraphQLParser.AST;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace OrchardCore.Apis.GraphQL.ValidationRules;

public class MaxNumberOfResultsValidationRule : IValidationRule
{
    private readonly int _maxNumberOfResults;
    private readonly MaxNumberOfResultsValidationMode _maxNumberOfResultsValidationMode;
    protected readonly IStringLocalizer S;
    private readonly ILogger _logger;

    public MaxNumberOfResultsValidationRule(
        IOptions<GraphQLSettings> options,
        IStringLocalizer<MaxNumberOfResultsValidationRule> localizer,
        ILogger<MaxNumberOfResultsValidationRule> logger)
    {
        var settings = options.Value;
        _maxNumberOfResults = settings.MaxNumberOfResults;
        _maxNumberOfResultsValidationMode = settings.MaxNumberOfResultsValidationMode;
        S = localizer;
        _logger = logger;
    }

    public ValueTask<INodeVisitor> GetPreNodeVisitorAsync(ValidationContext context)
        => ValueTask.FromResult<INodeVisitor>(null);

    public ValueTask<IVariableVisitor> GetVariableVisitorAsync(ValidationContext context)
        => ValueTask.FromResult<IVariableVisitor>(null);

    public ValueTask<INodeVisitor> GetPostNodeVisitorAsync(ValidationContext context)
    {
        // At this stage, the argument values that the resolvers get are known, whether they come from
        // a literal, a variable, or the default value of a variable.
        if (context.ArgumentValues is not null)
        {
            foreach (var (field, arguments) in context.ArgumentValues)
            {
                LimitArgument(context, field, arguments, "first");
                LimitArgument(context, field, arguments, "last");
            }
        }

        return ValueTask.FromResult<INodeVisitor>(null);
    }

    private void LimitArgument(ValidationContext context, GraphQLField field, IDictionary<string, ArgumentValue> arguments, string name)
    {
        if (!arguments.TryGetValue(name, out var argument))
        {
            return;
        }

        long? value = argument.Value switch
        {
            int number => number,
            long number => number,
            _ => null,
        };

        if (value < 0)
        {
            // Some databases return all the rows when the limit is negative.
            arguments[name] = new ArgumentValue(0, argument.Source);

            return;
        }

        if (value is null || value <= _maxNumberOfResults)
        {
            return;
        }

        // The default value of a field isn't chosen by the caller, so it's limited without an error.
        if (_maxNumberOfResultsValidationMode == MaxNumberOfResultsValidationMode.Enabled && argument.Source != ArgumentSource.FieldDefault)
        {
            context.ReportError(new ValidationError(
                context.Document.Source,
                "ArgumentInputError",
                S["'{0}' exceeds the maximum number of results for '{1}' ({2})", value.Value, name, _maxNumberOfResults],
                field));

            return;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("'{Value}' exceeds the maximum number of results for '{Name}' ({Total})", value.Value, name, _maxNumberOfResults);
        }

        arguments[name] = new ArgumentValue(_maxNumberOfResults, argument.Source);
    }
}
