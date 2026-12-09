using OrchardCore.Modules.Manifest;

namespace OrchardCore.Tests.Modules;

public sealed class ApplicationTargetsTests
{
    [Fact]
    public void ResolveModuleProjectReferences_SolutionBuild_EmbedsModuleNameAttributes()
    {
        var moduleNames = typeof(Program).Assembly
            .GetCustomAttributes<ModuleNameAttribute>()
            .Select(attribute => attribute.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(moduleNames);
        Assert.Contains("OrchardCore.Admin", moduleNames);
        Assert.Contains("OrchardCore.Contents", moduleNames);
        Assert.Contains("OrchardCore.Features", moduleNames);
        Assert.Contains("OrchardCore.Setup", moduleNames);
    }
}
