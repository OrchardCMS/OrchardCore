using System.Xml;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrchardCore.XmlRpc;
using OrchardCore.XmlRpc.Models;
using OrchardCore.XmlRpc.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.XmlRpc;

public class MethodCallModelBinderTests
{
    [Theory]
    [InlineData("<array><data><value>", "</value></data></array>")]
    [InlineData("<struct><member><name>a</name><value>", "</value></member></struct>")]
    public async Task BindModelAsync_DeeplyNestedValue_Throws(string open, string close)
    {
        await Assert.ThrowsAsync<XmlException>(() => BindAsync(CreateMethodCall(open, close, 5_000)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<!DOCTYPE methodCall>")]
    public async Task BindModelAsync_NestedValue_ReturnsAllLevels(string prolog)
    {
        var methodCall = await BindAsync(prolog + CreateMethodCall("<array><data><value>", "</value></data></array>", 100));

        var value = Assert.Single(methodCall.Params).Value;

        for (var level = 0; level < 100; level++)
        {
            value = Assert.Single(Assert.IsType<XRpcArray>(value).Data).Value;
        }

        Assert.Equal("text", value);
    }

    private static string CreateMethodCall(string open, string close, int depth)
    {
        var value = string.Concat(Enumerable.Repeat(open, depth)) + "<string>text</string>" + string.Concat(Enumerable.Repeat(close, depth));

        return $"<methodCall><methodName>test</methodName><params><param><value>{value}</value></param></params></methodCall>";
    }

    private static async Task<XRpcMethodCall> BindAsync(string body)
    {
        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddScoped<IXmlRpcReader, XmlRpcReader>().BuildServiceProvider(),
        };
        httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));

        var bindingContext = new DefaultModelBindingContext
        {
            ActionContext = new ActionContext { HttpContext = httpContext },
            ModelMetadata = new EmptyModelMetadataProvider().GetMetadataForType(typeof(XRpcMethodCall)),
        };

        await new MethodCallModelBinder().BindModelAsync(bindingContext);

        return Assert.IsType<XRpcMethodCall>(bindingContext.Result.Model);
    }
}
