using Microsoft.AspNetCore.Http.Features;

namespace OrchardCore.Tests.Modules.OrchardCore.FileStorage;

/// <summary>
/// A local storage endpoint that records the targets of the requests as they are sent on the wire, and doesn't find anything.
/// </summary>
internal sealed class RequestRecorder : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentQueue<string> _targets = new();

    private RequestRecorder(WebApplication app)
    {
        _app = app;
    }

    public string Url => _app.Urls.First();

    /// <summary>
    /// Gets the targets of the recorded requests, without the ones that only read the properties of the storage account.
    /// </summary>
    public string[] Targets => _targets.Where(target => !target.Contains("restype=account", StringComparison.Ordinal)).ToArray();

    public static async Task<RequestRecorder> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        var app = builder.Build();
        var recorder = new RequestRecorder(app);

        app.Run(context =>
        {
            recorder._targets.Enqueue(context.Features.Get<IHttpRequestFeature>().RawTarget);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.Headers["x-ms-error-code"] = "BlobNotFound";

            return Task.CompletedTask;
        });

        await app.StartAsync(TestContext.Current.CancellationToken);

        return recorder;
    }

    public ValueTask DisposeAsync()
    {
        return _app.DisposeAsync();
    }
}
