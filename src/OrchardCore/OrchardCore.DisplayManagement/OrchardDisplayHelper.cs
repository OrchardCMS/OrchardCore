using Microsoft.AspNetCore.Http;

namespace OrchardCore.DisplayManagement.Razor;

internal sealed class OrchardDisplayHelper : IOrchardDisplayHelper
{
    public OrchardDisplayHelper(HttpContext context, IShapeRenderer shapeRenderer)
    {
        HttpContext = context;
        ShapeRenderer = shapeRenderer;
    }

    public HttpContext HttpContext { get; }

    public IShapeRenderer ShapeRenderer { get; }
}
