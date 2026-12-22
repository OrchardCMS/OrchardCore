---
features:
  OrchardCore.MiniProfiler: Mini Profiler
---

# Mini Profiler

The Mini Profiler module integrates [MiniProfiler](https://miniprofiler.com/) with an Orchard Core tenant. It records request timings, MVC filters and views, rendered shapes, and YesSql database commands, then adds the MiniProfiler widget to authorized HTML pages.

Use it to investigate a specific performance problem. Profiling adds work to every request handled by an enabled tenant and can expose route names, SQL statements, and timing details, so it should not be broadly available on a production site.

## Enable the feature

Enable the **Mini Profiler** feature from **Tools → Features** for each tenant that you want to profile.

```json
{
  "steps": [
    {
      "name": "feature",
      "enable": [ "OrchardCore.MiniProfiler" ]
    }
  ]
}
```

## View profiling results

The module adds the widget to the `Footer` zone for MVC view and Razor Page results:

- **View Mini Profiler widget on front end pages** controls the widget on site pages.
- **View Mini Profiler widget on back end pages** controls the widget on admin pages.

The Administrator role receives both permissions by default. Grant either permission to another role from **Security → Roles** only when its members are allowed to inspect profiling data. The backend widget does not require a separate application option; it appears when the user has the backend permission.

On front end pages, the widget uses Mini Profiler's default position: the top-left corner. In the admin, it is docked to the middle of the edge where lines end, the right one or the left one in a right-to-left language, so that it stays clear of the menu and the top navbar, and its toggle hides or shows the profiles. The browser remembers whether the widget is collapsed, and the widget follows the admin's light or dark theme.

Click a timing in the widget to inspect the request. In addition to MiniProfiler's request, MVC, and view timings, Orchard Core contributes:

- `Shape: <shape-type>` steps for shapes rendered through display management.
- SQL custom timings from the YesSql connection used by the tenant.

Click the SQL duration of a timing to open the queries view. It lists the commands of the request in the order they ran, numbered from `#1`, each with its duration, its start time from the beginning of the request, the time to its first result, and the step that ran it. Hover over a badge to read more about it:

- **Duplicate** marks a command whose text already ran earlier in the same request. Repeated commands often point to a missing cache or to a query inside a loop.
- **Error** marks a command that threw an exception.

The rows between the queries show how long the request ran without queries and which step spent most of that time. In the timing tree and on the widget button, a red `!` marks the steps and requests that run duplicate or failing commands.

Requests that do not render an Orchard layout, such as APIs and decoupled responses, are still profiled but do not receive a widget. The widget also requires the active theme or admin theme to render the `Footer` zone.

## Configure MiniProfiler

The module registers the upstream `StackExchange.Profiling.MiniProfilerOptions` in each tenant container. Configure them with `OrchardCoreBuilder.ConfigureServices()` after calling `AddOrchardCms()`:

```csharp
builder.Services
    .AddOrchardCms()
    .ConfigureServices(tenantServices =>
        tenantServices.Configure<MiniProfilerOptions>(options =>
        {
            options.IgnoredPaths.Add("/health");
            options.PopupRenderPosition = RenderPosition.Right;
        }));
```

The module does not bind `MiniProfilerOptions` from an `OrchardCore_MiniProfiler` configuration section.

### Security

Widget permissions and MiniProfiler result authorization are separate:

- Orchard Core permissions determine whether the `MiniProfiler` shape is added to a frontend or admin layout.
- MiniProfiler's `ResultsAuthorize` or `ResultsAuthorizeAsync` delegate protects its result endpoints.
- `ShouldProfile` determines whether a request is recorded at all.

Enabling the feature does not configure a result authorization delegate. Configure one before using the module where untrusted users can access the site; hiding the widget alone does not protect stored results. Avoid granting widget permissions to the Anonymous role.

MiniProfiler handles its resource and result routes before Orchard Core's authentication middleware, so a delegate based on Orchard users should call `AuthenticateAsync()` explicitly rather than assume that `HttpContext.User` is populated.

### Reduce profiling overhead and noise

Useful upstream options include:

- `ShouldProfile` to limit profiling by environment, identity, path, endpoint, or another request property.
- `IgnoredPaths` to omit paths such as health checks or high-volume endpoints.
- `EnableMvcFilterProfiling` and `EnableMvcViewProfiling` to disable those timing groups.
- `MvcFilterMinimumSaveMs` and `MvcViewMinimumSaveMs` to discard short MVC timings.
- `TrackConnectionOpenClose` to omit database connection open and close timings.
- `ExcludeStackTraceSnippetFromCustomTimings` to avoid collecting stack snippets for custom timings.

The Orchard Core shape and YesSql integrations are active whenever the feature is active. They do not have separate module settings.

### Customize the widget

The module renders MiniProfiler's includes without per-page overrides, so the global options control the client. These include `PopupRenderPosition`, `PopupShowTrivial`, `PopupShowTimeWithChildren`, `PopupMaxTracesToShow`, `PopupStartHidden`, `PopupToggleKeyboardShortcut`, `ShowControls`, and `ColorScheme`.

For the complete upstream option reference and storage providers, see the [MiniProfiler documentation](https://miniprofiler.com/dotnet/).

## Storage and multiple instances

By default, results are held in the tenant's in-memory cache for 30 minutes. They are lost when the process restarts and are not shared between application instances. A widget request routed to another instance may therefore be unable to load its result.

For a multi-instance deployment, use session affinity while diagnosing or replace `MiniProfilerOptions.Storage` with a shared `IAsyncStorage` implementation. Storage providers are separate MiniProfiler packages and are not registered by this Orchard Core module. Apply the same result authorization regardless of the storage provider.

## Add custom timings

Code running during a profiled request can add steps through MiniProfiler's API:

```csharp
using StackExchange.Profiling;

using (MiniProfiler.Current?.Step("Load recommendations"))
{
    await recommendationService.LoadAsync();
}
```

`MiniProfiler.Current` is `null` when the request is not being profiled, so custom instrumentation should allow for that case. Other integrations, such as Entity Framework Core or external storage providers, require their corresponding MiniProfiler packages and registration; the Orchard Core module does not add them.

## Troubleshooting

### The widget does not appear

1. Confirm that `OrchardCore.MiniProfiler` is enabled for the current tenant.
2. Confirm that the current role has the frontend or backend widget permission for the page being viewed.
3. Test an MVC view or Razor Page that uses an Orchard layout and renders its `Footer` zone.
4. Check that `ShouldProfile` and `IgnoredPaths` allow the request.
5. In browser developer tools, check requests under `/mini-profiler-resources` and account for the tenant URL prefix or a customized `RouteBasePath`.

### A result is missing

Results expire from the default in-memory storage after 30 minutes. A process restart clears them, and another application instance has a different cache. Also verify that the result authorization delegate allows the current user.

### SQL or shape timings are missing

YesSql timings are produced only for database work executed through the tenant's wrapped YesSql connection. Shape timings appear only for shapes rendered through Orchard Core display management. Other data-access libraries and rendering pipelines need their own instrumentation.

## Videos

<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/tFLZ4Ha7PZE" title="Optimizing an Orchard Core app’s performance - Dojo Course 3 (40)" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>

This video finds what makes a page slow with the Mini Profiler.

<!-- video:mini-profiler -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/vKBbZ6mAe28" title="Mini Profiler: Find What Makes a Page Slow" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
