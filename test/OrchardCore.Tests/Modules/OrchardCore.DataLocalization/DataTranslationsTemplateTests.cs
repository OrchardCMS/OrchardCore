using System.Text;
using OrchardCore.BackgroundTasks;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization.Data;
using OrchardCore.Recipes.Services;
using OrchardCore.Tests.Apis.Context;
using DataLocalizationConstants = OrchardCore.Localization.Data.Constants;
using PermissionsDataLocalizationContext = OrchardCore.Roles.DataLocalizationContext;

namespace OrchardCore.DataLocalization.Tests;

/// <summary>
/// Checks the <c>OrchardCore.DataTranslations.pot</c> template, from which the translation packages provide the default
/// translations of data strings: it lists the data strings of a site set up with each setup recipe, the strings that
/// the Data Localization editor lists, except the permissions.
/// </summary>
public sealed class DataTranslationsTemplateTests
{
    private const string TemplateFileName = "OrchardCore.DataTranslations.pot";
    private const string UpdateVariable = "ORCHARDCORE_UPDATE_DATA_TRANSLATIONS";

    private static readonly string s_templatePath = Path.Combine("src", "OrchardCore.Modules", "OrchardCore.DataLocalization", TemplateFileName);

    [Fact]
    public async Task Template_SetupRecipes_ListsTheirDataStrings()
    {
        var recipeNames = await GetSetupRecipeNamesAsync();
        Assert.NotEmpty(recipeNames);

        var strings = new SortedDictionary<(string Context, string Name), SortedSet<string>>(StringTupleComparer.Instance);
        foreach (var (recipeName, descriptors) in await Task.WhenAll(recipeNames.Select(GetDataStringsAsync)))
        {
            foreach (var descriptor in descriptors)
            {
                var key = (descriptor.Context, descriptor.Name);
                if (!strings.TryGetValue(key, out var recipes))
                {
                    strings[key] = recipes = new SortedSet<string>(StringComparer.Ordinal);
                }

                recipes.Add(recipeName);
            }
        }

        var template = WriteTemplate(strings);
        var path = Path.Combine(FindRepositoryRoot(), s_templatePath);

        if (string.Equals(System.Environment.GetEnvironmentVariable(UpdateVariable), "true", StringComparison.OrdinalIgnoreCase))
        {
            await File.WriteAllTextAsync(path, template, new UTF8Encoding(false), TestContext.Current.CancellationToken);

            return;
        }

        var current = File.Exists(path)
            ? (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).ReplaceLineEndings("\n")
            : string.Empty;

        Assert.True(
            string.Equals(template, current, StringComparison.Ordinal),
            $"The data strings of the setup recipes changed, so '{s_templatePath.Replace('\\', '/')}' is out of date. " +
            $"Run 'dotnet test test/OrchardCore.Tests/OrchardCore.Tests.csproj --filter-method \"*.{nameof(Template_SetupRecipes_ListsTheirDataStrings)}\"' " +
            $"with the {UpdateVariable} environment variable set to 'true', and commit the template.");
    }

    private static async Task<string[]> GetSetupRecipeNamesAsync()
    {
        string[] names = [];

        // The shells are initialized by the first request otherwise.
        await SiteContext.ShellHost.InitializeAsync();

        var shellScope = await SiteContext.ShellHost.GetScopeAsync(ShellSettings.DefaultShellName);
        SiteContext.HttpContextAccessor.HttpContext = shellScope.ShellContext.CreateHttpContext();

        await shellScope.UsingAsync(async scope =>
        {
            // The recipes of the test project are not shipped.
            var harvesters = scope.ServiceProvider.GetServices<IRecipeHarvester>().Where(harvester => harvester is not TestRecipeHarvester);
            var recipes = await Task.WhenAll(harvesters.Select(harvester => harvester.HarvestRecipesAsync()));

            names = recipes
                .SelectMany(recipe => recipe)
                .Where(recipe => recipe.IsSetupRecipe)
                .Select(recipe => recipe.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.Ordinal)
                .ToArray();
        });

        SiteContext.HttpContextAccessor.HttpContext = null;

        return names;
    }

    private static async Task<(string RecipeName, IEnumerable<DataLocalizedString> Descriptors)> GetDataStringsAsync(string recipeName)
    {
        using var context = new SiteContext { RecipeName = recipeName };
        await context.InitializeAsync();

        // The data strings are listed by providers that Data Localization enables.
        await context.UsingTenantScopeAsync(async scope =>
        {
            var featuresManager = scope.ServiceProvider.GetRequiredService<IShellFeaturesManager>();
            var features = (await featuresManager.GetAvailableFeaturesAsync())
                .Where(feature => feature.Id == "OrchardCore.DataLocalization")
                .ToArray();

            await featuresManager.EnableFeaturesAsync(features, force: true);
        });

        await context.WaitForDeferredTasksAsync(TestContext.Current.CancellationToken);

        var descriptors = new List<DataLocalizedString>();
        await context.UsingTenantScopeAsync(async scope =>
        {
            foreach (var provider in scope.ServiceProvider.GetServices<ILocalizationDataProvider>())
            {
                descriptors.AddRange((await provider.GetDescriptorsAsync())
                    .Where(descriptor => !string.IsNullOrWhiteSpace(descriptor.Context) && !string.IsNullOrWhiteSpace(descriptor.Name))
                    .Where(descriptor => !IsPermission(descriptor)));
            }
        });

        return (recipeName, descriptors);
    }

    /// <summary>
    /// Whether a string is the description or the category of a permission. These are templates filled with data, such
    /// as "Edit {0}" with the name of each content type, or "Manage {0} translations" with the name of each culture of
    /// the site, so they are not listed one by one.
    /// </summary>
    private static bool IsPermission(DataLocalizedString descriptor)
    {
        var context = PermissionsDataLocalizationContext.Permission();

        return descriptor.Context == context ||
            descriptor.Context.StartsWith(context + DataLocalizationConstants.ContextSeparator, StringComparison.Ordinal);
    }

    private static string WriteTemplate(SortedDictionary<(string Context, string Name), SortedSet<string>> strings)
    {
        var output = new StringBuilder();
        output.Append("msgid \"\"\nmsgstr \"\"\n");
        output.Append("\"Project-Id-Version: OrchardCore.DataTranslations\\n\"\n");
        output.Append("\"MIME-Version: 1.0\\n\"\n");
        output.Append("\"Content-Type: text/plain; charset=UTF-8\\n\"\n");
        output.Append("\"Content-Transfer-Encoding: 8bit\\n\"\n");
        output.Append("\"X-OrchardCore-Catalog-Schema: 1\\n\"\n");

        foreach (var ((context, name), recipes) in strings)
        {
            output.Append('\n');
            output.Append("#. Setup recipes: ").AppendJoin(", ", recipes).Append('\n');
            output.Append("msgctxt \"").Append(Escape(DataLocalizationConstants.PortableObjectContextPrefix + context)).Append("\"\n");
            output.Append("msgid \"").Append(Escape(name)).Append("\"\n");
            output.Append("msgstr \"\"\n");
        }

        return output.ToString();
    }

    private static string Escape(string value)
        => value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\t", "\\t", StringComparison.Ordinal);

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OrchardCore.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root, holding OrchardCore.slnx, was not found.");
    }

    private sealed class StringTupleComparer : IComparer<(string Context, string Name)>
    {
        public static readonly StringTupleComparer Instance = new();

        public int Compare((string Context, string Name) x, (string Context, string Name) y)
        {
            var result = string.CompareOrdinal(x.Context, y.Context);

            return result != 0 ? result : string.CompareOrdinal(x.Name, y.Name);
        }
    }
}
