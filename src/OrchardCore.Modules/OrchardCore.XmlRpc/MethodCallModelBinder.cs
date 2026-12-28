using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.XmlRpc.Models;
using OrchardCore.XmlRpc.Services;

namespace OrchardCore.XmlRpc;

public class MethodCallModelBinder : IModelBinder
{
    // Far more than any client needs: a value in a nested array or struct is three elements deeper.
    private const int MaxDepth = 1000;

    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        if (bindingContext.ModelType == typeof(XRpcMethodCall))
        {
            var mapper = bindingContext.HttpContext.RequestServices.GetRequiredService<IXmlRpcReader>();
            var bodyTextContent = string.Empty;
            // For some reasons we can't use XElement.LoadAsync. This method fails on big request body. I tested this with a picture with 2 MB of size.
            // This code is maybe bad. Because if someone send a very big XML to this endpoint the server will die a out of memory exception.
            using (var reader = new StreamReader(bindingContext.HttpContext.Request.Body, Encoding.UTF8, true, 1024, true))
            {
                bodyTextContent = await reader.ReadToEndAsync();
            }

            EnsureMaxDepth(bodyTextContent);

            var element = XElement.Parse(bodyTextContent);

            bindingContext.Result = ModelBindingResult.Success(mapper.MapToMethodCall(element));
        }
    }

    // XElement gets slower with every level, and the XML-RPC reader maps nested values by recursion.
    // A stack overflow can't be caught and ends the process, so refuse such a request before both.
    private static void EnsureMaxDepth(string content)
    {
        // The same settings as XElement.Parse, to accept the same documents.
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Parse,
            MaxCharactersFromEntities = 10_000_000,
        };

        using var reader = XmlReader.Create(new StringReader(content), settings);

        while (reader.Read())
        {
            if (reader.Depth > MaxDepth)
            {
                throw new XmlException($"The XML-RPC request is nested deeper than {MaxDepth} levels.");
            }
        }
    }
}
