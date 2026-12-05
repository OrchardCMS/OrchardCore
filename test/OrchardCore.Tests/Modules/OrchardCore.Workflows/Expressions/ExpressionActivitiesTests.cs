using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Implementation;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Theming;
using OrchardCore.DisplayManagement.Views;
using OrchardCore.DisplayManagement.Zones;
using OrchardCore.Environment.Extensions;
using OrchardCore.Localization;
using OrchardCore.Scripting;
using OrchardCore.Tests.Modules.OrchardCore.Workflows.Variables;
using OrchardCore.Tests.Stubs;
using OrchardCore.Workflows.Activities;
using OrchardCore.Workflows.Drivers;
using OrchardCore.Workflows.Models;
using OrchardCore.Workflows.Services;
using OrchardCore.Workflows.ViewModels;

namespace OrchardCore.Tests.Modules.OrchardCore.Workflows.Expressions;

// The activities whose expressions have a syntax each: the new shape with each syntax, and the legacy pairs.
public sealed class ExpressionActivitiesTests
{
    private readonly Mock<IWorkflowScriptEvaluator> _scriptEvaluator = new();
    private readonly Mock<IWorkflowExpressionEvaluator> _liquidEvaluator = new();

    [Theory]
    [InlineData("true", "True")]
    [InlineData("false", "False")]
    public async Task IfElse_LiteralCondition_TakesItsOutcome(string condition, string outcome)
    {
        var task = new IfElseTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<IfElseTask>())
        {
            Condition = new WorkflowExpression<bool>(condition, WorkflowExpressionSyntaxes.Literal),
        };

        using var context = CreateContext();

        var result = await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal([outcome], result.Outcomes);
    }

    [Fact]
    public async Task IfElse_ConditionWithASyntax_IsUsedInsteadOfTheLegacyPair()
    {
        _liquidEvaluator.Setup(x => x.EvaluateAsync(It.Is<WorkflowExpression<bool>>(e => e.Expression == "{{ new }}"), It.IsAny<WorkflowExecutionContext>(), null)).ReturnsAsync(true);
        var task = new IfElseTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<IfElseTask>())
        {
            Syntax = WorkflowScriptSyntax.JavaScript,
            Condition = new WorkflowExpression<bool>("{{ new }}", WorkflowExpressionSyntaxes.Liquid),
            LiquidCondition = new WorkflowExpression<bool>("{{ legacy }}"),
        };

        using var context = CreateContext();

        var result = await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal(["True"], result.Outcomes);
        _scriptEvaluator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task IfElse_LegacyJavaScript_EvaluatesTheCondition()
    {
        _scriptEvaluator.Setup(x => x.EvaluateAsync(It.Is<WorkflowExpression<bool>>(e => e.Expression == "1 < 2"), It.IsAny<WorkflowExecutionContext>(), It.IsAny<IGlobalMethodProvider[]>())).ReturnsAsync(true);
        var task = new IfElseTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<IfElseTask>())
        {
            Condition = new WorkflowExpression<bool>("1 < 2"),
        };

        using var context = CreateContext();

        var result = await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal(["True"], result.Outcomes);
    }

    [Fact]
    public async Task WhileLoop_LiteralCondition_IsDone()
    {
        var task = new WhileLoopTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<WhileLoopTask>())
        {
            Condition = new WorkflowExpression<bool>("false", WorkflowExpressionSyntaxes.Literal),
        };

        using var context = CreateContext();

        var result = await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal(["Done"], result.Outcomes);
    }

    [Fact]
    public async Task ForLoop_LiteralBounds_Iterate()
    {
        using var context = CreateContext();
        var task = new ForLoopTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForLoopTask>())
        {
            From = new WorkflowExpression<double>("2", WorkflowExpressionSyntaxes.Literal),
            To = new WorkflowExpression<double>("4", WorkflowExpressionSyntaxes.Literal),
            Step = new WorkflowExpression<double>("1", WorkflowExpressionSyntaxes.Literal),
        };

        var result = await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal(["Iterate"], result.Outcomes);
        Assert.Equal(2d, context.Properties["x"]);
    }

    [Fact]
    public async Task ForLoop_LegacyNumbers_AreReadWithoutAScript()
    {
        using var context = CreateContext();
        var task = new ForLoopTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForLoopTask>())
        {
            // Simulate a workflow upgraded from 3.x where UpperBoundInclusive is absent.
            Properties = new JsonObject(),
            From = new WorkflowExpression<double>("0"),
            To = new WorkflowExpression<double>("0"),
            Step = new WorkflowExpression<double>("1"),
        };

        var result = await task.ExecuteAsync(context, new ActivityContext());

        Assert.Null(task.UpperBoundInclusive);
        Assert.Equal(["Done"], result.Outcomes);
        _scriptEvaluator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ForLoop_NewTask_DefaultsToUpperBoundInclusive()
    {
        using var context = CreateContext();
        var task = new ForLoopTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForLoopTask>())
        {
            From = new WorkflowExpression<double>("0", WorkflowExpressionSyntaxes.Literal),
            To = new WorkflowExpression<double>("3", WorkflowExpressionSyntaxes.Literal),
            Step = new WorkflowExpression<double>("1", WorkflowExpressionSyntaxes.Literal),
        };

        Assert.True(task.UpperBoundInclusive);

        var actual = await ExecuteForLoopAsync(task, context);

        Assert.Equal([0d, 1d, 2d, 3d], actual);
    }

    [Fact]
    public async Task ForLoop_NullUpperBoundInclusive_DefaultsToExclusive()
    {
        using var context = CreateContext();
        var task = new ForLoopTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForLoopTask>())
        {
            Properties = new JsonObject(),
            From = new WorkflowExpression<double>("0", WorkflowExpressionSyntaxes.Literal),
            To = new WorkflowExpression<double>("3", WorkflowExpressionSyntaxes.Literal),
            Step = new WorkflowExpression<double>("1", WorkflowExpressionSyntaxes.Literal),
        };

        Assert.Null(task.UpperBoundInclusive);

        var actual = await ExecuteForLoopAsync(task, context);

        Assert.Equal([0d, 1d, 2d], actual);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task ForLoopDisplayDriver_Edit_MapsUpperBoundInclusiveOrFalseWhenNull(bool? storedValue, bool expected)
    {
        var task = new ForLoopTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForLoopTask>());
        if (storedValue is null)
        {
            task.Properties = new JsonObject();
        }
        else
        {
            task.UpperBoundInclusive = storedValue;
        }

        var driver = CreateForLoopDisplayDriver();
        var shapeFactory = CreateShapeFactory();
        var rootShape = new ZoneHolding(() => shapeFactory.CreateAsync("ContentZone"));
        var editorContext = new BuildEditorContext(rootShape, string.Empty, isNew: false, string.Empty, shapeFactory, null, null);

        var result = await ((IDisplayDriver<IActivity>)driver).BuildEditorAsync(task, editorContext);
        await result.ApplyAsync(editorContext);

        var viewModel = Assert.IsAssignableFrom<ForLoopTaskViewModel>(((ShapeResult)result).Shape);
        Assert.Equal(expected, viewModel.UpperBoundInclusive);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ForLoopDisplayDriver_UpdateAsync_PersistsUpperBoundInclusive(bool upperBoundInclusive)
    {
        var task = new ForLoopTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForLoopTask>())
        {
            Properties = new JsonObject(),
        };

        var updater = new Mock<IUpdateModel>();
        updater.Setup(m => m.ModelState).Returns(new ModelStateDictionary());
        updater
            .Setup(m => m.TryUpdateModelAsync(It.IsAny<ForLoopTaskViewModel>(), It.IsAny<string>()))
            .Callback<ForLoopTaskViewModel, string>((model, _) =>
            {
                model.From = new() { Expression = "0", Syntax = WorkflowExpressionSyntaxes.Literal };
                model.To = new() { Expression = "3", Syntax = WorkflowExpressionSyntaxes.Literal };
                model.Step = new() { Expression = "1", Syntax = WorkflowExpressionSyntaxes.Literal };
                model.LoopVariableName = "x";
                model.UpperBoundInclusive = upperBoundInclusive;
            })
            .ReturnsAsync(true);

        var driver = CreateForLoopDisplayDriver();
        var updateContext = new UpdateEditorContext(new Shape(), string.Empty, isNew: false, string.Empty, null, null, updater.Object);

        await driver.UpdateAsync(task, updateContext);

        Assert.Equal(upperBoundInclusive, task.UpperBoundInclusive);
    }

    [Theory]
    [InlineData("0", "3", "1", false, new double[] { 0, 1, 2 })]
    [InlineData("0", "3", "1", true, new double[] { 0, 1, 2, 3 })]
    [InlineData("-2", "1", "1", false, new double[] { -2, -1, 0 })]
    [InlineData("-2", "1", "1", true, new double[] { -2, -1, 0, 1 })]
    [InlineData("3", "0", "-1", false, new double[] { 3, 2, 1 })]
    [InlineData("3", "0", "-1", true, new double[] { 3, 2, 1, 0 })]
    [InlineData("0", "5", "-1", false, new double[] { })]
    [InlineData("0", "5", "-1", true, new double[] { })]
    [InlineData("5", "0", "1", false, new double[] { })]
    [InlineData("5", "0", "1", true, new double[] { })]
    public async Task ForLoop_BoundsAndStep_ProducesExpectedIterations(string from, string to, string step, bool upperBoundInclusive, double[] expected)
    {
        using var context = CreateContext();
        var task = CreateForLoopTask(from, to, step, upperBoundInclusive);

        var actual = await ExecuteForLoopAsync(task, context);

        Assert.Equal(expected, actual);
        Assert.False(task.IsLooping);
    }

    [Fact]
    public async Task ForLoop_ZeroStep_ThrowsInvalidOperationException()
    {
        using var context = CreateContext();
        var task = CreateForLoopTask("0", "5", "0", upperBoundInclusive: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => task.ExecuteAsync(context, new ActivityContext()));
    }

    [Fact]
    public async Task ForLoop_ReenteredWithSmallerFrom_StartsAtNewFrom()
    {
        using var context = CreateContext();
        var task = CreateForLoopTask("5", "6", "1", upperBoundInclusive: false);

        var firstRun = await ExecuteForLoopAsync(task, context);

        task.From = new WorkflowExpression<double>("2", WorkflowExpressionSyntaxes.Literal);
        task.To = new WorkflowExpression<double>("4", WorkflowExpressionSyntaxes.Literal);

        var secondRun = await ExecuteForLoopAsync(task, context);

        Assert.Equal([5d], firstRun);
        Assert.Equal([2d, 3d], secondRun);
    }

    [Fact]
    public async Task ForLoop_EmptyLoopVariableName_SetsLastResultWithoutAddingProperty()
    {
        using var context = CreateContext();
        var task = CreateForLoopTask("0", "2", "1", upperBoundInclusive: false);
        task.LoopVariableName = string.Empty;

        var values = await ExecuteForLoopAsync(task, context);

        Assert.Equal([0d, 1d], values);
        Assert.Empty(context.Properties);
    }

    private ForLoopTask CreateForLoopTask(string from, string to, string step, bool upperBoundInclusive)
        => new(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForLoopTask>())
        {
            From = new WorkflowExpression<double>(from, WorkflowExpressionSyntaxes.Literal),
            To = new WorkflowExpression<double>(to, WorkflowExpressionSyntaxes.Literal),
            Step = new WorkflowExpression<double>(step, WorkflowExpressionSyntaxes.Literal),
            UpperBoundInclusive = upperBoundInclusive,
        };

    private static async Task<List<double>> ExecuteForLoopAsync(ForLoopTask task, WorkflowExecutionContext context)
    {
        var values = new List<double>();
        var activityContext = new ActivityContext();

        while (true)
        {
            var result = await task.ExecuteAsync(context, activityContext);

            if (result.Outcomes.Contains("Done"))
            {
                break;
            }

            Assert.Equal(["Iterate"], result.Outcomes);
            values.Add(Convert.ToDouble(context.LastResult, CultureInfo.InvariantCulture));
        }

        return values;
    }

    [Fact]
    public async Task ForEach_LiteralList_IteratesItsItems()
    {
        using var context = CreateContext();
        var task = new ForEachTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForEachTask>())
        {
            Enumerable = new WorkflowExpression<IEnumerable<object>>("a, b", WorkflowExpressionSyntaxes.Literal),
        };

        var result = await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal(["Iterate"], result.Outcomes);
        Assert.Equal("a", context.Properties["x"]);
    }

    [Fact]
    public async Task ForEach_LiquidListWithASyntax_ReadsTheRenderedJson()
    {
        _liquidEvaluator.Setup(x => x.EvaluateAsync(It.IsAny<WorkflowExpression<object>>(), It.IsAny<WorkflowExecutionContext>(), null)).ReturnsAsync("[\"x\", \"y\"]");
        using var context = CreateContext();
        var task = new ForEachTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<ForEachTask>())
        {
            Enumerable = new WorkflowExpression<IEnumerable<object>>("{{ items | json }}", WorkflowExpressionSyntaxes.Liquid),
        };

        await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal("x", context.Properties["x"]?.ToString());
    }

    [Fact]
    public async Task SetOutputAndSetProperty_LiteralValues_AreStored()
    {
        using var context = CreateContext();
        var setOutput = new SetOutputTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<SetOutputTask>())
        {
            OutputName = "Message",
            Value = new WorkflowExpression<object>("hello", WorkflowExpressionSyntaxes.Literal),
        };
        var setProperty = new SetPropertyTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<SetPropertyTask>())
        {
            PropertyName = "Name",
            Value = new WorkflowExpression<object>("world", WorkflowExpressionSyntaxes.Literal),
        };

        await setOutput.ExecuteAsync(context, new ActivityContext());
        await setProperty.ExecuteAsync(context, new ActivityContext());

        Assert.Equal("hello", context.Output["Message"]);
        Assert.Equal("world", context.Properties["Name"]);
    }

    [Fact]
    public async Task SetVariable_LiteralValue_IsConvertedToTheVariableType()
    {
        var task = new SetVariableTask(CreateManager(), new PassThroughStringLocalizerFactory(), Localizer<SetVariableTask>())
        {
            VariableName = "count",
            Value = new WorkflowExpression<object>("41", WorkflowExpressionSyntaxes.Literal),
        };
        using var context = new WorkflowExecutionContext(
            new WorkflowType { Variables = [new WorkflowVariableDefinition { Name = "count", TypeName = "number" }] },
            new Workflow { WorkflowId = "workflow" },
            null,
            null,
            null,
            null,
            null,
            [],
            TestVariableTypes.CreateProvider());

        await task.ExecuteAsync(context, new ActivityContext());

        Assert.Equal(41d, context.Properties["count"]);
    }

    [Fact]
    public async Task Correlate_LegacyLiquidAndLiteral_SetTheCorrelationId()
    {
        _liquidEvaluator.Setup(x => x.EvaluateAsync(It.Is<WorkflowExpression<string>>(e => e.Expression == "{{ id }}"), It.IsAny<WorkflowExecutionContext>(), null)).ReturnsAsync(" from-liquid ");
        using var context = CreateContext();
        var legacy = new CorrelateTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<CorrelateTask>())
        {
            Syntax = WorkflowScriptSyntax.Liquid,
            Value = new WorkflowExpression<string>("{{ id }}"),
        };

        await legacy.ExecuteAsync(context, new ActivityContext());

        Assert.Equal("from-liquid", context.CorrelationId);

        var literal = new CorrelateTask(CreateManager(), new NullStringLocalizerFactory(), Localizer<CorrelateTask>())
        {
            Value = new WorkflowExpression<string>(" order-1 ", WorkflowExpressionSyntaxes.Literal),
        };

        await literal.ExecuteAsync(context, new ActivityContext());

        Assert.Equal("order-1", context.CorrelationId);
    }

    private ForLoopTaskDisplayDriver CreateForLoopDisplayDriver()
    {
        var validator = new WorkflowExpressionInputValidator(
            CreateManager(),
            new PassThroughStringLocalizerFactory(),
            new PassThroughStringLocalizer<WorkflowExpressionInputValidator>());

        return new ForLoopTaskDisplayDriver(validator, Localizer<ForLoopTaskDisplayDriver>());
    }

    private static IShapeFactory CreateShapeFactory()
    {
        var shapeTable = new ShapeTable(
            new Dictionary<string, ShapeDescriptor>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, ShapeBinding>(StringComparer.OrdinalIgnoreCase));

        var services = new ServiceCollection()
            .AddScoped<ILoggerFactory, NullLoggerFactory>()
            .AddScoped<IThemeManager, ThemeManager>()
            .AddScoped<IShapeFactory, DefaultShapeFactory>()
            .AddScoped<IExtensionManager, StubExtensionManager>()
            .AddScoped<IShapeTableManager, TestShapeTableManager>()
            .AddSingleton(shapeTable)
            .BuildServiceProvider();

        return services.GetRequiredService<IShapeFactory>();
    }

    private IWorkflowExpressionManager CreateManager()
        => TestExpressions.CreateManager(_scriptEvaluator.Object, _liquidEvaluator.Object);

    private static PassThroughStringLocalizer<T> Localizer<T>()
        => new();

    private static WorkflowExecutionContext CreateContext()
        => new(new WorkflowType(), new Workflow { WorkflowId = "workflow" }, null, null, null, null, null, []);
}
