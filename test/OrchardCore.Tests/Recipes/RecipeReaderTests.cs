using System.Text;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using OrchardCore.Recipes.Services;

namespace OrchardCore.Recipes;

public class RecipeReaderTests
{
    [Fact]
    public async Task GetRecipeDescriptor_RecipeWithComments_ReadsTheDescription()
    {
        const string recipe = """
            {
              "name": "Sample",
              "displayName": "Sample recipe",
              // A note for the maintainers of the recipe.
              "description": "A short description.",
              "issetuprecipe": false,
              "steps": []
            }
            """;

        var reader = new RecipeReader(NullLogger<RecipeReader>.Instance);

        var descriptor = await reader.GetRecipeDescriptorAsync("Recipes", new InMemoryFileInfo("sample.recipe.json", recipe), null);

        Assert.Equal("Sample recipe", descriptor.DisplayName);
        Assert.Equal("A short description.", descriptor.Description);
    }

    private sealed class InMemoryFileInfo : IFileInfo
    {
        private readonly byte[] _content;

        public InMemoryFileInfo(string name, string content)
        {
            Name = name;
            _content = Encoding.UTF8.GetBytes(content);
        }

        public bool Exists => true;

        public long Length => _content.Length;

        public string PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;

        public bool IsDirectory => false;

        public Stream CreateReadStream() => new MemoryStream(_content);
    }
}
