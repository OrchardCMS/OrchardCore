using GraphQL;
using GraphQL.SystemTextJson;
using GraphQL.Types;
using GraphQL.Validation;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Apis.GraphQL;
using OrchardCore.Apis.GraphQL.ValidationRules;

namespace OrchardCore.Tests.Apis.GraphQL.ValidationRules;

public class MaxNumberOfResultsValidationRuleTests
{
    private const int MaxNumberOfResults = 100;

    public static TheoryData<string, string> TooLargeValues => new()
    {
        { "{ items(first: 5000) }", null },
        { "query ($n: Int) { items(first: $n) }", """{ "n": 5000 }""" },
        { "query ($n: Int = 5000) { items(first: $n) }", null },
        { "query ($n: Int!) { ...f } fragment f on Query { items(first: $n) }", """{ "n": 5000 }""" },
    };

    [Theory]
    [MemberData(nameof(TooLargeValues))]
    public async Task ExecuteAsync_ValueExceedsMaximumInDisabledMode_LimitsValue(string query, string variables)
    {
        var (result, first, _) = await ExecuteAsync(query, variables, MaxNumberOfResultsValidationMode.Disabled);

        Assert.Null(result.Errors);
        Assert.Equal(MaxNumberOfResults, Assert.Single(first));
    }

    [Theory]
    [MemberData(nameof(TooLargeValues))]
    public async Task ExecuteAsync_ValueExceedsMaximumInEnabledMode_ReturnsError(string query, string variables)
    {
        var (result, first, _) = await ExecuteAsync(query, variables, MaxNumberOfResultsValidationMode.Enabled);

        Assert.Contains("exceeds the maximum number of results", Assert.Single(result.Errors).Message);
        Assert.Empty(first);
    }

    [Theory]
    [InlineData(MaxNumberOfResultsValidationMode.Disabled)]
    [InlineData(MaxNumberOfResultsValidationMode.Enabled)]
    public async Task ExecuteAsync_NegativeValue_IsTreatedAsZero(MaxNumberOfResultsValidationMode mode)
    {
        var (result, first, last) = await ExecuteAsync("query ($n: Int) { a: items(first: -1) b: items(last: $n) }", """{ "n": -1 }""", mode);

        Assert.Null(result.Errors);
        Assert.All(first, value => Assert.Equal(0, value));
        Assert.All(last, value => Assert.Equal(0, value));
        Assert.Equal(2, first.Count);
    }

    [Theory]
    [InlineData(MaxNumberOfResultsValidationMode.Disabled)]
    [InlineData(MaxNumberOfResultsValidationMode.Enabled)]
    public async Task ExecuteAsync_ValueWithinMaximum_KeepsValue(MaxNumberOfResultsValidationMode mode)
    {
        var (result, first, last) = await ExecuteAsync("query ($n: Int) { a: items(first: 100) b: items(first: 7, last: $n) }", """{ "n": 20 }""", mode);

        Assert.Null(result.Errors);
        Assert.Equal([7, 100], first.Order());
        Assert.Equal([0, 20], last.Order());
    }

    [Fact]
    public async Task ExecuteAsync_LastExceedsMaximum_LimitsValue()
    {
        var (result, _, last) = await ExecuteAsync("query ($n: Int) { items(last: $n) }", """{ "n": 5000 }""", MaxNumberOfResultsValidationMode.Disabled);

        Assert.Null(result.Errors);
        Assert.Equal(MaxNumberOfResults, Assert.Single(last));
    }

    private static async Task<(ExecutionResult Result, List<int> First, List<int> Last)> ExecuteAsync(string query, string variables, MaxNumberOfResultsValidationMode mode)
    {
        var first = new List<int>();
        var last = new List<int>();

        var root = new ObjectGraphType { Name = "Query" };
        root.Field<IntGraphType>("items")
            .Argument<IntGraphType>("first")
            .Argument<IntGraphType>("last")
            .Resolve(context =>
            {
                lock (first)
                {
                    first.Add(context.GetArgument<int>("first"));
                    last.Add(context.GetArgument<int>("last"));
                }

                return 0;
            });

        var localizer = new Mock<IStringLocalizer<MaxNumberOfResultsValidationRule>>();
        localizer.Setup(x => x[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string name, object[] arguments) => new LocalizedString(name, string.Format(CultureInfo.InvariantCulture, name, arguments)));

        var rule = new MaxNumberOfResultsValidationRule(
            Options.Create(new GraphQLSettings { MaxNumberOfResults = MaxNumberOfResults, MaxNumberOfResultsValidationMode = mode }),
            localizer.Object,
            NullLogger<MaxNumberOfResultsValidationRule>.Instance);

        using var schema = new Schema { Query = root };

        var result = await new DocumentExecuter().ExecuteAsync(new ExecutionOptions
        {
            Schema = schema,
            Query = query,
            UserContext = new GraphQLUserContext(),
            Variables = variables is null ? Inputs.Empty : new GraphQLSerializer().Deserialize<Inputs>(variables),
            ValidationRules = DocumentValidator.CoreRules.Append(rule),
        });

        return (result, first, last);
    }
}
