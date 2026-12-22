using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Tests.DisplayManagement;

public class ShapeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Constructor_NoType_Throws(string type)
        => Assert.ThrowsAny<ArgumentException>(() => new Shape(type));

    [Fact]
    public void Add_Items_AreOrderedByPosition()
    {
        var shape = new Shape("Parent")
            .Add(new Shape("Third"), "10")
            .Add(new Shape("First"), "before")
            .Add(new Shape("Second") { Position = "1" })
            .Add(null as Shape);

        Assert.Equal(["First", "Second", "Third"], shape.Items.Select(item => item.Type));

        shape.Add(new Shape("Last"), "after");

        Assert.Equal(["First", "Second", "Third", "Last"], shape.Items.Select(item => item.Type));
    }

    [Fact]
    public void Add_NoPosition_IsAtZero()
    {
        var shape = new Shape("Parent")
            .Add(new Shape("Third"), "1")
            .Add(new Shape("Second"))
            .Add(new Shape("First"), "-1");

        Assert.Equal(["First", "Second", "Third"], shape.Items.Select(item => item.Type));
    }

    [Fact]
    public void Add_NullContent_AddsNothing()
    {
        var shape = new Shape("Parent").Add(null as IHtmlContent).Add(null as string);

        Assert.False(shape.HasItems);
        Assert.Empty(shape.Items);
    }

    [Fact]
    public void Add_RenderedZone_Throws()
    {
        var zone = Shape.FromHtml(new HtmlString("rendered"));

        Assert.Throws<InvalidOperationException>(() => zone.Add(new Shape("Late")));
    }

    [Fact]
    public void GetItem_Name_ReturnsTheItem()
    {
        var item = new Shape("Item") { Name = "HtmlBodyPart" };
        var shape = new Shape("Parent").Add(new Shape("Item")).Add(item);

        Assert.Same(item, shape.GetItem("HtmlBodyPart"));
        Assert.Null(shape.GetItem("TitlePart"));
        Assert.True(shape.RemoveItem("HtmlBodyPart"));
        Assert.False(shape.RemoveItem("HtmlBodyPart"));
        Assert.Single(shape.Items);
    }

    [Fact]
    public void GetOrAddZone_NewName_CreatesTheZoneOnce()
    {
        var shape = new Shape("Layout") { ZoneType = "ContentZone" };

        Assert.Null(shape.GetZone("Footer"));
        Assert.Empty(shape.Zones);

        var zone = shape.GetOrAddZone("Footer");

        Assert.Equal("ContentZone", zone.Type);
        Assert.Equal("Footer", zone.Name);
        Assert.Same(zone, shape.GetOrAddZone("Footer"));
        Assert.Same(zone, shape.GetZone("Footer"));
        Assert.Same(zone, Assert.Single(shape.Zones));

        // The names of the zones are the ones of the placement, which are case-sensitive.
        Assert.Null(shape.GetZone("footer"));
    }

    [Fact]
    public void HasZone_EmptyZone_IsFalse()
    {
        var shape = new Shape("Layout");
        shape.GetOrAddZone("Footer");

        Assert.False(shape.HasZone("Missing"));
        Assert.False(shape.HasZone("Footer"));
        Assert.False(shape.HasAnyZone());

        shape.GetOrAddZone("Footer").Add("text");

        Assert.True(shape.HasZone("Footer"));
        Assert.True(shape.HasAnyZone());
        Assert.False(shape.HasAnyZone("Footer"));
    }

    [Fact]
    public void AddZone_SameName_ReplacesTheZone()
    {
        var shape = new Shape("Layout");
        shape.GetOrAddZone("Header");
        shape.GetOrAddZone("Content");

        var zone = Shape.FromHtml(new HtmlString("body"));
        zone.Name = "Header";
        shape.AddZone(zone);

        Assert.Same(zone, shape.GetZone("Header"));
        Assert.Equal(["Header", "Content"], shape.Zones.Select(zone => zone.Name));
        Assert.Same(zone, shape.RemoveZone("Header"));
        Assert.Null(shape.RemoveZone("Header"));

        shape.ClearZones();

        Assert.Empty(shape.Zones);
    }

    [Fact]
    public void GetModel_OtherType_Throws()
    {
        var shape = new Shape("Greeting", new GreetingViewModel());

        var exception = Assert.Throws<InvalidOperationException>(shape.GetModel<string>);

        Assert.Contains("'Greeting'", exception.Message);
        Assert.Contains(typeof(string).FullName, exception.Message);
    }

    [Fact]
    public void GetModel_ShapeOrBaseType_ReturnsIt()
    {
        var model = new GreetingViewModel();
        var shape = new Shape("Greeting", model);

        Assert.Same(shape, shape.GetModel<Shape>());
        Assert.Same(model, shape.GetModel<object>());
        Assert.Null(new Shape("Greeting").GetModel<GreetingViewModel>());
    }

    [Fact]
    public void GetModel_Arguments_CreatesTheModelOnce()
    {
        var shape = new Shape("Greeting", new ShapeArguments
        {
            ["name"] = "World",
            ["Count"] = "3",
            ["Style"] = "currency",
            ["other"] = 42,
        });

        var model = shape.GetModel<GreetingViewModel>();

        Assert.Equal("World", model.Name);
        Assert.Equal(3, model.Count);
        Assert.Equal(DataType.Currency, model.Style);
        Assert.Same(model, shape.GetModel<GreetingViewModel>());

        // The arguments that are not properties of the model are still available.
        Assert.Equal(42, shape.Arguments["Other"]);
    }

    [Fact]
    public void SetArgument_PropertyOfTheModel_SetsIt()
    {
        var model = new GreetingViewModel { Count = 1 };
        var shape = new Shape("Greeting", model);

        shape.SetArgument("name", "World");
        shape.SetArgument("Count", null);
        shape.SetArgument("Other", 42);

        Assert.Equal("World", model.Name);
        Assert.Equal(0, model.Count);
        Assert.Equal(42, shape.Arguments["Other"]);
        Assert.False(shape.Arguments.ContainsKey("Name"));
    }

    [Fact]
    public void WithType_Shape_KeepsTheContentWithoutTheRenderingSettings()
    {
        var shape = new Shape("Pager_Next", new GreetingViewModel())
        {
            Name = "Next",
            DisplayType = "Summary",
            Id = "next",
        };
        shape.Classes.Add("active");
        shape.AddAlternate("Pager_Next__1").AddWrapper("Wrapper").Cache("next");
        shape.Add("item").GetOrAddZone("Content");

        var copy = shape.WithType("Pager_Link");

        Assert.Equal("Pager_Link", copy.Type);
        Assert.Same(shape.Model, copy.Model);
        Assert.Equal("Next", copy.Name);
        Assert.Equal("Summary", copy.DisplayType);
        Assert.Equal("next", copy.Id);
        Assert.Equal(["active"], copy.Classes);
        Assert.Single(copy.Items);
        Assert.NotNull(copy.GetZone("Content"));
        Assert.Empty(copy.Alternates);
        Assert.Empty(copy.Wrappers);
        Assert.Null(copy.CacheContext);

        Assert.Equal("Pager_Next", shape.Type);
        Assert.Equal(["Pager_Next__1"], shape.Alternates);
        Assert.NotNull(shape.CacheContext);
    }

    [Fact]
    public void Cache_SameId_ReturnsTheSameSettings()
    {
        var shape = new Shape("Foo");

        Assert.Null(shape.CacheContext);

        var context = shape.Cache("foo").AddContext("user");

        Assert.Same(context, shape.Cache("foo"));
        Assert.Same(context, shape.CacheContext);
        Assert.NotSame(context, shape.Cache("bar"));
    }

    [Fact]
    public void GetTagBuilder_HtmlSettings_AreRendered()
    {
        var shape = new Shape("Foo") { Id = "foo", TagName = "div" };
        shape.Classes.Add("a");
        shape.Classes.Add("b");
        shape.Attributes["data-x"] = "1";

        using var writer = new StringWriter();
        shape.GetTagBuilder("li").WriteTo(writer, HtmlEncoder.Default);

        Assert.Equal("""<div class="a b" data-x="1" id="foo"></div>""", writer.ToString());
        Assert.Equal("li", new Shape("Foo").GetTagBuilder("li").TagName);
    }

    private sealed class GreetingViewModel
    {
        public string Name { get; set; }

        public int Count { get; set; }

        public DataType Style { get; set; }
    }

    [Theory]
    [InlineData("Left", "Left", null, null)]
    [InlineData("Left;2", "Left", "2", null)]
    [InlineData("Left_4", "Left", null, "4")]
    [InlineData("Left_lg-4;2", "Left", "2", "lg-4")]
    [InlineData("Left;2_4", "Left", "2", "4")]
    public void Column_SetFromAString_ParsesItsModifiers(string value, string name, string position, string width)
    {
        var column = new Shape("Test") { Column = value }.Column;

        Assert.Equal(name, column.Name);
        Assert.Equal(position, column.Position);
        Assert.Equal(width, column.Width);
    }
}
