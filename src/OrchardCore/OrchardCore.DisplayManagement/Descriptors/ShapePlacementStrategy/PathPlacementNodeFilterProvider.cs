using Microsoft.AspNetCore.Http;

namespace OrchardCore.DisplayManagement.Descriptors.ShapePlacementStrategy;

public class PathPlacementNodeFilterProvider : IPlacementNodeFilterProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PathPlacementNodeFilterProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string Key => "path";

    public Func<ShapePlacementContext, bool> CreateFilter(object expression)
    {
        var paths = Array.ConvertAll(PlacementFilterExpression.GetValues(expression), NormalizePath);

        // A path that ends with '*' is a prefix, the other ones match with or without a trailing slash.
        var prefixes = paths.Where(path => path.EndsWith('*')).Select(path => path[..^1]).ToArray();
        var exactPaths = paths.Where(path => !path.EndsWith('*')).Select(path => path.TrimEnd('/')).ToArray();

        return _ => _httpContextAccessor.HttpContext?.Request.Path.Value is { } requestPath &&
            (Array.Exists(prefixes, prefix => requestPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) ||
            Array.Exists(exactPaths, path => requestPath.AsSpan().TrimEnd('/').Equals(path, StringComparison.OrdinalIgnoreCase)));
    }

    private static string NormalizePath(string path)
    {
        if (path.StartsWith("~/", StringComparison.Ordinal))
        {
            return path[1..];
        }
        else if (!path.StartsWith('/'))
        {
            return "/" + path;
        }
        else
        {
            return path;
        }
    }
}
