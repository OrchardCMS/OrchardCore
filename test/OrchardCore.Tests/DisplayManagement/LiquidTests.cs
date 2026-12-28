using System.Text.Json;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Fluid;
using OrchardCore.ContentFields.Fields;
using OrchardCore.ContentManagement;
using OrchardCore.Liquid;
using OrchardCore.Tests.Apis.Context;

namespace OrchardCore.Tests.DisplayManagement;

public class LiquidTests
{
    [Fact]
    public async Task RenderString_InvalidTemplate_RendersParserError()
    {
        var source = $"{Guid.NewGuid()} " + "{{ 'unclosed'";

        var result = await RenderRequestValueAsync(source, _ => { });

        Assert.StartsWith("End of tag &#x27;}}&#x27; was expected at (1:51)", result);
    }

    [Fact]
    public async Task ComparingTextField_Default_ReturnsCorrectValue()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% if Model.ContentItem.Content.MyPart.myField.Text == "Some test value" %}true{% else %}false{% endif %}
                """;

            var contentItem = new ContentItem();
            contentItem.GetOrCreate<MyPart>();
            contentItem.Alter<MyPart>(x => x.Text = "Some text");
            contentItem.Alter<MyPart>(x =>
            {
                x.GetOrCreate<TextField>("myField");
                x.Alter<TextField>("myField", f => f.Text = "Some test value");
            });

            var json = JConvert.SerializeObject(contentItem);

            var testModel = JConvert.DeserializeObject<ContentItem>(json);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("true", result);
        });
    }

    [Fact]
    public async Task ComparingDateTimeField_Default_ReturnsCorrectValue()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                            {% assign myDate = "2024-05-14 08:00:00Z" | date %}
                            {% assign myDateField = Model.ContentItem.Content.MyPart.myField.Value | date %}
                            {% if myDateField == myDate %}true{% else %}false{% endif %}
                            """;

            var contentItem = new ContentItem();
            contentItem.GetOrCreate<MyPart>();
            contentItem.Alter<MyPart>(x => x.Text = "Some text");
            contentItem.Alter<MyPart>(x =>
            {
                x.GetOrCreate<DateTimeField>("myField");
                x.Alter<DateTimeField>("myField", f => f.Value = new DateTime(2024, 5, 14, 8, 0, 0, DateTimeKind.Utc));
            });

            var json = JConvert.SerializeObject(contentItem);

            var testModel = JConvert.DeserializeObject<ContentItem>(json);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Contains("true", result);
        });
    }

    [Fact]
    public async Task ComparingNumericField_Default_ReturnsCorrectValue()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% if Model.ContentItem.Content.MyPart.myField.Value == 123 %}true{% else %}false{% endif %}
                """;

            var contentItem = new ContentItem();
            contentItem.GetOrCreate<MyPart>();
            contentItem.Alter<MyPart>(x => x.Text = "Some text");
            contentItem.Alter<MyPart>(x =>
            {
                x.GetOrCreate<MyField>("myField");
                x.Alter<MyField>("myField", f => f.Value = 123);
            });

            var json = JConvert.SerializeObject(contentItem);

            var testModel = JConvert.DeserializeObject<ContentItem>(json);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("true", result);
        });
    }

    [Fact]
    public async Task SortingContentItems_Default_SortTheArrayOnIntegerField()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                unsorted:{% for action in Model %}{{ action.Content.HotActionsPart.Order.Value }}{% endfor %}
                {% assign hotActions = Model | sort: "Content.HotActionsPart.Order.Value" %}
                sorted:{% for action in hotActions %}{{ action.Content.HotActionsPart.Order.Value }}{% endfor %}
                """;

            var json = JConvert.SerializeObject(FakeContentItems);

            var testModel = JConvert.DeserializeObject<ContentItem[]>(json);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("unsorted:302040605010sorted:102030405060", result.ReplaceLineEndings(""));
        });
    }

    [Fact]
    public async Task FilteringContentItems_Default_FilterTheArrayOnBooleanField()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                total:{{Model | size}}
                {% assign hotActions = Model | where: "Content.HotActionsPart.AddtoHotActionsMenu.Value", true %}
                filtered:{{ hotActions | size }}
                """;

            var json = JConvert.SerializeObject(FakeContentItems);

            var testModel = JConvert.DeserializeObject<ContentItem[]>(json);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("total:6filtered:5", result.ReplaceLineEndings(""));
        });
    }

    [Fact]
    public async Task FilteringAndSortingContentItems_Default_FilterAndSortTheArrayOnContentFields()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                original:{% for action in Model%}{{ action.Content.HotActionsPart.Order.Value }}{% endfor %}
                {% assign hotActions = Model | where: "Content.HotActionsPart.AddtoHotActionsMenu.Value", true | sort: "Content.HotActionsPart.Order.Value" %}
                filtered_sorted:{% for action in hotActions %}{{ action.Content.HotActionsPart.Order.Value }}{% endfor %}
                """;

            var json = JConvert.SerializeObject(FakeContentItems);

            var testModel = JConvert.DeserializeObject<ContentItem[]>(json);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("original:302040605010filtered_sorted:1030405060", result.ReplaceLineEndings(""));
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_CompareSingleValueWithString()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign greeting = Model -%}
                {% if greeting == "hello" %}Hello, world!{% else %}No match{% endif %}
                """;

            // Create a StringValues with a single value
            var testModel = new StringValues("hello");

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("Hello, world!", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_CompareMultipleValuesWithString()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                {% if values == "hello" %}Found hello!{% else %}No match{% endif %}
                """;

            // Create a StringValues with multiple values, one of which is "hello"
            var testModel = new StringValues(["hi", "hello", "hey"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            // StringValues with multiple values should concatenate for string comparison
            Assert.Equal("No match", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_SupportContainsCheck()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                {% if values contains "hello" %}Found hello!{% else %}No match{% endif %}
                """;

            // Create a StringValues with multiple values, one of which is "hello"
            var testModel = new StringValues(["hi", "hello", "hey"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("Found hello!", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_SupportArrayIteration()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                {% for value in values %}{{ value }}{% unless forloop.last %},{% endunless %}{% endfor %}
                """;

            // Create a StringValues with multiple values
            var testModel = new StringValues(["apple", "banana", "cherry"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("apple,banana,cherry", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_SupportArrayIndexing()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                First: {{ values[0] }}, Second: {{ values[1] }}, Last: {{ values.last }}
                """;

            // Create a StringValues with multiple values
            var testModel = new StringValues(["first", "second", "third"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("First: first, Second: second, Last: third", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_SupportSizeProperty()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                Size: {{ values.size }}, Count: {{ values | size }}
                """;

            // Create a StringValues with three values
            var testModel = new StringValues(["one", "two", "three"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("Size: 3, Count: 3", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_SupportFirstAndLastProperties()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                First: {{ values.first }}, Last: {{ values.last }}
                """;

            // Create a StringValues with multiple values
            var testModel = new StringValues(["alpha", "beta", "gamma"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("First: alpha, Last: gamma", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_HandlesEmptyValues()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                {% if values == empty %}Empty!{% else %}Not empty{% endif %}
                Size: {{ values.size }}
                """;

            // Create an empty StringValues
            var testModel = new StringValues();

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("Empty!Size: 0", result.ReplaceLineEndings(""));
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_CompareSingleValueAsString()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign greeting = Model -%}
                String value: {{ greeting }}
                {% if greeting == "hello" %}Match!{% else %}No match{% endif %}
                """;

            // Create a StringValues with a single value
            var testModel = new StringValues("hello");

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("String value: helloMatch!", result.ReplaceLineEndings(""));
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_ConcatenateMultipleValuesForStringComparison()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                String value: {{ values }}
                {% if values == "helloworld" %}Match!{% else %}No match{% endif %}
                """;

            // Create a StringValues with multiple values
            var testModel = new StringValues(["hello", "world"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("String value: helloworldMatch!", result.ReplaceLineEndings(""));
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_SupportBooleanConversion()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                {% if values %}Has values!{% else %}No values{% endif %}
                """;

            // Create a StringValues with values - should be truthy
            var testModel = new StringValues(["test"]);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            Assert.Equal("Has values!", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_EmptyBeTruthy()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            var template = """
                {% assign values = Model -%}
                {% if values %}Has values!{% else %}No values{% endif %}
                """;

            // Create an empty StringValues - should still be truthy based on implementation
            var testModel = new StringValues();

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template,
                NullEncoder.Default,
                testModel);

            // According to the implementation, StringValuesValue.ToBooleanValue() always returns true.
            // This mimics the behavior of the ArrayValue in Fluid.
            Assert.Equal("Has values!", result);
        });
    }

    [Fact]
    public async Task StringValuesValue_Default_HtmlEncodeOutput()
    {
        var context = new SiteContext();
        await context.InitializeAsync();
        await context.UsingTenantScopeAsync(async scope =>
        {
            const string template = "{{ Model }}";
            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            var result = await liquidTemplateManager.RenderStringAsync(template, HtmlEncoder.Default, new StringValues("""<script>alert("xss")</script>"""));

            Assert.Equal("&lt;script&gt;alert(&quot;xss&quot;)&lt;/script&gt;", result);
        });
    }

    [Fact]
    public async Task RequestQueryStringValues_Default_HtmlEncodeOutput()
    {
        var result = await RenderRequestValueAsync("{{ Request.Query.q }}", request =>
        {
            request.QueryString = new QueryString("""?q=<script>alert("xss")</script>""");
        });

        Assert.Equal("&lt;script&gt;alert(&quot;xss&quot;)&lt;/script&gt;", result);
    }

    [Fact]
    public async Task RequestHeaderStringValues_Default_HtmlEncodeOutput()
    {
        var result = await RenderRequestValueAsync("{{ Request.Headers.test }}", request =>
        {
            request.Headers["test"] = """<script>alert("xss")</script>""";
        });

        Assert.Equal("&lt;script&gt;alert(&quot;xss&quot;)&lt;/script&gt;", result);
    }

    [Fact]
    public async Task RequestFormStringValues_Default_HtmlEncodeOutput()
    {
        var result = await RenderRequestValueAsync("{{ Request.Form.q }}", request =>
        {
            request.ContentType = "application/x-www-form-urlencoded";
            request.Form = new FormCollection(new Dictionary<string, StringValues>
            {
                ["q"] = """<script>alert("xss")</script>""",
            });
        });

        Assert.Equal("&lt;script&gt;alert(&quot;xss&quot;)&lt;/script&gt;", result);
    }

    public static ContentItem[] FakeContentItems => new[] { "30_true", "20_false", "40_true", "60_true", "50_true", "10_true" }.Select(x => CreateFakeContentItem(decimal.Parse(x.Split('_')[0]), x.Split('_')[1] == "true")).ToArray();

    public static ContentItem CreateFakeContentItem(decimal order, bool addtoHotActionsMenu)
    {
        var contentItem = new ContentItem();
        contentItem.GetOrCreate<ContentPart>("HotActionsPart");
        contentItem.Alter<ContentPart>("HotActionsPart", x =>
        {
            x.GetOrCreate<BooleanField>("AddtoHotActionsMenu");
            x.Alter<BooleanField>("AddtoHotActionsMenu", f => f.Value = addtoHotActionsMenu);

            x.GetOrCreate<NumericField>("Order");
            x.Alter<NumericField>("Order", f => f.Value = order);
        });
        return contentItem;
    }

    public class MyPart : ContentPart
    {
        public string Text { get; set; }
    }

    public class MyField : ContentField
    {
        public int Value { get; set; }
    }

    private static async Task<string> RenderRequestValueAsync(string template, Action<HttpRequest> configureRequest)
    {
        var context = new SiteContext();
        await context.InitializeAsync();

        string result = null;

        await context.UsingTenantScopeAsync(async scope =>
        {
            var request = SiteContext.HttpContextAccessor.HttpContext.Request;
            configureRequest(request);

            var liquidTemplateManager = scope.ServiceProvider.GetRequiredService<ILiquidTemplateManager>();
            result = await liquidTemplateManager.RenderStringAsync(template, HtmlEncoder.Default);
        });

        return result;
    }
}
