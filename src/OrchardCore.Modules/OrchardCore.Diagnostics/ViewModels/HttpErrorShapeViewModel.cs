using System.Net;
using OrchardCore.DisplayManagement;

namespace OrchardCore.Diagnostics.ViewModels;

/// <summary>
/// The model of the <c>HttpError</c> shape.
/// </summary>
public class HttpErrorShapeViewModel
{
    private static readonly AlternateCache<HttpStatusCode> s_alternates = new(static code =>
    [
        $"HttpError__{(int)code}",
        $"HttpError__{code}",
    ]);

    public HttpErrorShapeViewModel(int? code)
    {
        Code = code;

        if (code.HasValue && Enum.IsDefined((HttpStatusCode)code))
        {
            HttpStatusCode = (HttpStatusCode)code;
        }
    }

    public int? Code { get; set; }

    /// <summary>
    /// The status code, or <see langword="null"/> when it is not a standard one.
    /// </summary>
    public HttpStatusCode? HttpStatusCode { get; }

    /// <summary>
    /// Creates the shape of an HTTP error, with alternates to customize the template of each status code.
    /// </summary>
    /// <param name="code">The status code.</param>
    public static Shape CreateShape(int? code)
    {
        var model = new HttpErrorShapeViewModel(code);
        var shape = new Shape("HttpError", model);

        return model.HttpStatusCode.HasValue
            ? shape.AddAlternates(s_alternates.Get(model.HttpStatusCode.Value))
            : shape;
    }
}
