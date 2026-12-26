using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("OrchardCoreCms", "../OrchardCore.Cms.Web/OrchardCore.Cms.Web.csproj")
    .WithExternalHttpEndpoints();

var app = builder.Build();

await app.RunAsync();
