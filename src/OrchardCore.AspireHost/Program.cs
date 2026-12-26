using System;
using System.Runtime.Versioning;
using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var cms = builder.AddDotnetProject("OrchardCoreCms", "../OrchardCore.Cms.Web/OrchardCore.Cms.Web.csproj")
    .WithExternalHttpEndpoints();

// Without an IDE, Aspire asks MSBuild how to run the web project, which fails for a cross-targeting project
// unless it's given a target framework, so use the one of this host. An IDE launches the project itself, and
// Aspire refuses to use some of them when a build environment is set.
if (builder.Configuration["DEBUG_SESSION_PORT"] is null)
{
    var hostFramework = new FrameworkName(AppContext.TargetFrameworkName);

    cms.WithBuildEnvironment("TargetFramework", $"net{hostFramework.Version}");
}

var app = builder.Build();

await app.RunAsync();
