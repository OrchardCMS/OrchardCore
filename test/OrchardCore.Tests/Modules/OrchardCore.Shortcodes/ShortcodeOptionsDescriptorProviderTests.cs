using OrchardCore.Shortcodes;
using OrchardCore.Shortcodes.Providers;
using OrchardCore.Shortcodes.Services;

namespace OrchardCore.Tests.Modules.OrchardCore.Shortcodes;

public class ShortcodeOptionsDescriptorProviderTests
{
    [Fact]
    public async Task DiscoverAsync_ShortcodeWithoutCategories_ReturnsEmptyCategories()
    {
        var services = new ServiceCollection();
        services.AddShortcode<LocaleShortcodeProvider>("no-describe");
        services.AddShortcode<LocaleShortcodeProvider>("no-categories", describe => describe.Hint = "No categories");
        services.AddShortcode<LocaleShortcodeProvider>("null-categories", describe => describe.Categories = null);
        services.AddShortcode<LocaleShortcodeProvider>("empty-categories", describe => describe.Categories = []);
        services.AddShortcode<LocaleShortcodeProvider>("categorized", describe => describe.Categories = ["Media"]);

        using var serviceProvider = services.BuildServiceProvider();
        var provider = new ShortcodeOptionsDescriptorProvider(serviceProvider.GetRequiredService<IOptions<ShortcodeOptions>>());

        var descriptors = (await provider.DiscoverAsync()).ToDictionary(descriptor => descriptor.Name);

        Assert.Empty(descriptors["no-describe"].Categories);
        Assert.Empty(descriptors["no-categories"].Categories);
        Assert.Empty(descriptors["null-categories"].Categories);
        Assert.Empty(descriptors["empty-categories"].Categories);
        Assert.Equal(["Media"], descriptors["categorized"].Categories);
    }
}
