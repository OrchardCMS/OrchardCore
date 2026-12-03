using OrchardCore.DisplayManagement.Manifest;
using OrchardCore.Environment.Extensions;
using OrchardCore.Modules.Manifest;
using OrchardCore.Themes.Models;

namespace OrchardCore.Tests.Themes;

public sealed class ThemeEntryTests
{
    [Theory]
    [InlineData("TheAdmin", "TheAdmin")]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Constructor_ThemeManifest_SetsTheBaseTheme(string baseTheme, string expected)
    {
        var entry = new ThemeEntry(CreateExtension(new ThemeAttribute { BaseTheme = baseTheme }));

        Assert.Equal(expected, entry.BaseTheme);
    }

    [Fact]
    public void Constructor_ModuleManifest_HasNoBaseTheme()
    {
        var entry = new ThemeEntry(CreateExtension(new ModuleAttribute()));

        Assert.Null(entry.BaseTheme);
    }

    private static IExtensionInfo CreateExtension(ModuleAttribute moduleInfo)
    {
        var manifest = new Mock<IManifestInfo>();
        manifest.SetupGet(x => x.ModuleInfo).Returns(moduleInfo);

        var extension = new Mock<IExtensionInfo>();
        extension.SetupGet(x => x.Manifest).Returns(manifest.Object);

        return extension.Object;
    }
}
