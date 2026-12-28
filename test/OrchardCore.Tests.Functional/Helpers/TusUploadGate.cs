using Microsoft.Playwright;

namespace OrchardCore.Tests.Functional.Helpers;

/// <summary>
/// Holds every TUS <c>PATCH</c> request of a page until <see cref="ReleaseAsync"/> is called,
/// so uploads stay in progress for as long as a test needs them to (e.g. to pause and resume them).
/// </summary>
/// <remarks>
/// A fixed delay races with slow CI runners: the upload can finish before the test clicks pause.
/// The URL is matched with a predicate because a glob such as <c>**/*api/media/tus*</c> does not
/// match the <c>PATCH</c> requests, which go to <c>/api/media/tus/{fileId}</c>.
/// </remarks>
public sealed class TusUploadGate
{
    private readonly IPage _page;
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private TusUploadGate(IPage page)
    {
        _page = page;
    }

    public static async Task<TusUploadGate> HoldAsync(IPage page)
    {
        var gate = new TusUploadGate(page);
        await page.RouteAsync(IsTusRequest, gate.HandleAsync);

        return gate;
    }

    /// <summary>
    /// Lets the held and future TUS requests through and removes the route.
    /// </summary>
    public async Task ReleaseAsync()
    {
        _released.TrySetResult();
        await _page.UnrouteAsync(IsTusRequest, HandleAsync);
    }

    private static bool IsTusRequest(string url)
        => url.Contains("/api/media/tus", StringComparison.OrdinalIgnoreCase);

    private async Task HandleAsync(IRoute route)
    {
        if (route.Request.Method == "PATCH")
        {
            await _released.Task;
        }

        try
        {
            await route.ContinueAsync();
        }
        catch (PlaywrightException)
        {
            // The request was aborted while it was held, e.g. because the upload was paused.
        }
    }
}
