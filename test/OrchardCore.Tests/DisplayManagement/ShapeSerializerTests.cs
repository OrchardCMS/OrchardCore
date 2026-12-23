using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Shapes;

namespace OrchardCore.Tests.DisplayManagement;

public class ShapeSerializerTests
{
    [Fact]
    public void ShapeToJson_Shape_DescribesItWithoutTheValuesOfItsModel()
    {
        var shape = new Shape("Login", new LoginViewModel { Password = "secret" })
        {
            DisplayType = "Detail",
            Alternates = ["Login__Admin"],
        };
        shape.GetOrAddZone("Footer").Add(new Shape("Copyright"));

        var json = shape.ShapeToJson().ToString();

        Assert.Contains("\"Login\"", json);
        Assert.Contains("\"Detail\"", json);
        Assert.Contains("\"Login__Admin\"", json);
        Assert.Contains("\"Footer\"", json);
        Assert.Contains("\"Copyright\"", json);
        Assert.Contains(nameof(LoginViewModel), json);
        Assert.DoesNotContain("secret", json);
    }

    [Fact]
    public void ShapeToJson_RecursiveShapes_SerializesThemOnce()
    {
        var alpha = new Shape("Alpha");
        var beta = new Shape("Beta", new ShapeArguments { ["Name"] = "beta" }).Add(alpha);
        alpha.Add(beta);

        var json = alpha.ShapeToJson().ToString();

        Assert.Contains("\"Beta\"", json);
        Assert.Contains("\"beta\"", json);
    }

    private sealed class LoginViewModel
    {
        public string Password { get; set; }
    }
}
