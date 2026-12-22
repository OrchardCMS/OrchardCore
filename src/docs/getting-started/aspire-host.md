# Run with the Aspire host

The Orchard Core repository includes `OrchardCore.AspireHost`, an [Aspire](https://aspire.dev/) app host for local development. It runs the `OrchardCore.Cms.Web` project with the Aspire dashboard, which shows its endpoints, console output, traces, metrics and structured logs. You can add the services your work depends on to the host, such as Redis, so that they start with the application.

!!! warning
    `OrchardCore.AspireHost` is a development tool, not a template for production deployments.

## Prerequisites

- The .NET SDK selected by the `global.json` file of the repository.
- The [Aspire CLI](https://aspire.dev/get-started/install-cli/), which provides the dashboard and the orchestrator the host uses.
- A running container runtime, such as Docker Desktop or Podman, for the services that run in containers.
- A trusted ASP.NET Core development certificate for the default `https` launch profile. Run `dotnet dev-certs https --trust` to create and trust one.

## Start the host

Run this command from the root of the repository, or set `OrchardCore.AspireHost` as the startup project of your IDE:

```bash
dotnet run --project src/OrchardCore.AspireHost
```

To run the dashboard over HTTP, use the `http` launch profile:

```bash
dotnet run --project src/OrchardCore.AspireHost --launch-profile http
```

Open the dashboard from the login link the host prints, wait for the `OrchardCoreCms` resource to run, and open its endpoint to set up or browse the site. The site is the same as when you run `OrchardCore.Cms.Web` directly: its data is in `src/OrchardCore.Cms.Web/App_Data`.

Press `Ctrl+C` in the terminal to stop the host and the resources it started.

## Resources

The resources are declared in `src/OrchardCore.AspireHost/Program.cs`:

| Resource | Description |
| --- | --- |
| `OrchardCoreCms` | The `OrchardCore.Cms.Web` project. The host configures it to send its telemetry to the dashboard, see [OpenTelemetry](../reference/modules/OpenTelemetry/README.md). |
| `antivirus` | A ClamAV container, used only by the tenants that enable the [ClamAV feature](../reference/modules/Antivirus/README.md). The first start takes longer, while its image is downloaded. |

## Example: add Redis

This example isn't part of the host. It shows how to add a service to it, here a Redis container for the [Redis features](../reference/modules/Redis/README.md). Other services follow the same steps.

1. Add the `Aspire.Hosting.Redis` package to `OrchardCore.AspireHost.csproj`, and its version to `Directory.Packages.props`. Use the same version as `Aspire.Hosting.AppHost`.

2. In `Program.cs`, declare the Redis resource before the `OrchardCoreCms` one:

    ```csharp
    var redis = builder.AddRedis("redis");
    ```

3. Add these calls to the ones that configure the `OrchardCoreCms` resource. They set the `OrchardCore:Redis:Configuration` key to the connection string of the container, and start the application once Redis is ready:

    ```csharp
    .WithEnvironment("OrchardCore__Redis__Configuration", redis)
    .WaitFor(redis)
    ```

4. Start the host, set up the site, and enable the features to try in **Tools → Features**, such as **Redis Cache**, **Redis Bus** or **Redis Lock**.

The host only provides the configuration: each tenant uses a service once its features are enabled.
