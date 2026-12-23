using System.Text;
using System.Text.Json.Nodes;
using OrchardCore.BackgroundTasks;
using OrchardCore.Environment.Shell;
using OrchardCore.Localization.Data;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;
using OrchardCore.Tests.Apis.Context;
using AdminMenuDataLocalizationContext = OrchardCore.AdminMenu.DataLocalizationContext;
using ContentFieldsDataLocalizationContext = OrchardCore.ContentFields.DataLocalizationContext;
using ContentTypesDataLocalizationContext = OrchardCore.ContentTypes.DataLocalizationContext;
using DataLocalizationConstants = OrchardCore.Localization.Data.Constants;
using PermissionsDataLocalizationContext = OrchardCore.Roles.DataLocalizationContext;

namespace OrchardCore.DataLocalization.Tests;

/// <summary>
/// Checks the <c>{Project}.DataTranslations.pot</c> templates, from which the translation packages provide the default
/// translations of data strings. Together they list the data strings of a site set up with each setup recipe, the
/// strings that the Data Localization editor lists, except the permissions. Each string is in the template of the module
/// or theme that creates it: the one of the setup recipe, or the one whose migrations or content parts create the string.
/// </summary>
public sealed class DataTranslationsTemplateTests
{
    private const string TemplateFileSuffix = ".DataTranslations.pot";
    private const string UpdateVariable = "ORCHARDCORE_UPDATE_DATA_TRANSLATIONS";

    private static readonly string[] s_projectsPaths =
    [
        Path.Combine("src", "OrchardCore.Modules"),
        Path.Combine("src", "OrchardCore.Themes"),
    ];

    /// <summary>
    /// The modules whose migrations or content parts create data strings, as the setup recipes using these modules don't
    /// hold them. The name of a content part is localized with the context of the content types.
    /// </summary>
    private static readonly Dictionary<(string Context, string Name), string> s_moduleStrings = new()
    {
        [(ContentTypesDataLocalizationContext.ContentType, "Alias")] = "OrchardCore.Alias",
        [(ContentTypesDataLocalizationContext.ContentType, "Autoroute")] = "OrchardCore.Autoroute",
        [(ContentTypesDataLocalizationContext.ContentType, "Bag")] = "OrchardCore.Flows",
        [(ContentTypesDataLocalizationContext.ContentType, "Flow")] = "OrchardCore.Flows",
        [(ContentTypesDataLocalizationContext.ContentType, "Button")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "Form")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "FormElement")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "FormElementLabel")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "FormElementValidation")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "FormInputElement")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "FormInputElementVisibility")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "Input")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "Label")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "Select")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "Text Area")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "TextArea")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "Validation")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "Validation Summary")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "ValidationSummary")] = "OrchardCore.Forms",
        [(ContentTypesDataLocalizationContext.ContentType, "HtmlBody")] = "OrchardCore.Html",
        [(ContentTypesDataLocalizationContext.ContentType, "List")] = "OrchardCore.Lists",
        [(ContentTypesDataLocalizationContext.ContentType, "MarkdownBody")] = "OrchardCore.Markdown",
        [(ContentFieldsDataLocalizationContext.ContentField("ContentMenuItemPart"), "Selected Content Item")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "Content Menu Item")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "Html Menu Item")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "Link Menu Item")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "LinkMenuItem")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "Menu")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "MenuItemPermission")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "MenuItemsList")] = "OrchardCore.Menu",
        [(ContentTypesDataLocalizationContext.ContentType, "Re Captcha")] = "OrchardCore.ReCaptcha",
        [(ContentTypesDataLocalizationContext.ContentType, "ReCaptcha")] = "OrchardCore.ReCaptcha",
        [(ContentTypesDataLocalizationContext.ContentType, "Taxonomy")] = "OrchardCore.Taxonomies",
        [(ContentTypesDataLocalizationContext.ContentType, "Title")] = "OrchardCore.Title",
    };

    [Fact]
    public async Task Templates_SetupRecipes_ListTheirDataStrings()
    {
        var setupRecipes = await GetSetupRecipesAsync();
        Assert.NotEmpty(setupRecipes);

        var projects = new SortedDictionary<string, SortedSet<(string Context, string Name)>>(StringComparer.Ordinal);
        var unknownStrings = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var (recipe, descriptors) in await Task.WhenAll(setupRecipes.Select(GetDataStringsAsync)))
        {
            foreach (var descriptor in descriptors)
            {
                var project = GetProject(recipe, descriptor);

                if (project is null)
                {
                    unknownStrings.Add($"'{descriptor.Name}' ({descriptor.Context}), with the '{recipe.Name}' recipe");

                    continue;
                }

                if (!projects.TryGetValue(project, out var strings))
                {
                    projects[project] = strings = new SortedSet<(string Context, string Name)>(StringTupleComparer.Instance);
                }

                strings.Add((descriptor.Context, descriptor.Name));
            }
        }

        Assert.True(
            unknownStrings.Count == 0,
            $"The setup recipes don't hold these data strings: {string.Join(", ", unknownStrings)}. " +
            $"Add them to '{nameof(s_moduleStrings)}' in '{nameof(DataTranslationsTemplateTests)}', with the module whose migrations or content parts create them.");

        var root = FindRepositoryRoot();
        var templates = projects.ToDictionary(project => GetTemplatePath(root, project.Key), project => WriteTemplate(project.Key, project.Value));

        // A template is also out of date when its project has no data string left.
        var existingPaths = s_projectsPaths
            .SelectMany(path => Directory.EnumerateDirectories(Path.Combine(root, path)))
            .SelectMany(path => Directory.EnumerateFiles(path, "*" + TemplateFileSuffix))
            .ToArray();

        if (string.Equals(System.Environment.GetEnvironmentVariable(UpdateVariable), "true", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var path in existingPaths.Except(templates.Keys))
            {
                File.Delete(path);
            }

            foreach (var (path, template) in templates)
            {
                await File.WriteAllTextAsync(path, template, new UTF8Encoding(false), TestContext.Current.CancellationToken);
            }

            return;
        }

        var outdatedPaths = new List<string>(existingPaths.Except(templates.Keys));

        foreach (var (path, template) in templates)
        {
            var current = File.Exists(path)
                ? (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).ReplaceLineEndings("\n")
                : string.Empty;

            if (!string.Equals(template, current, StringComparison.Ordinal))
            {
                outdatedPaths.Add(path);
            }
        }

        Assert.True(
            outdatedPaths.Count == 0,
            $"The data strings of the setup recipes changed, so these templates are out of date: " +
            $"{string.Join(", ", outdatedPaths.Select(path => Path.GetRelativePath(root, path).Replace('\\', '/')).Order(StringComparer.Ordinal))}. " +
            $"Run 'dotnet test test/OrchardCore.Tests/OrchardCore.Tests.csproj --filter-method \"*.{nameof(Templates_SetupRecipes_ListTheirDataStrings)}\"' " +
            $"with the {UpdateVariable} environment variable set to 'true', and commit the templates.");
    }

    private static async Task<SetupRecipe[]> GetSetupRecipesAsync()
    {
        SetupRecipe[] setupRecipes = [];

        // The shells are initialized by the first request otherwise.
        await SiteContext.ShellHost.InitializeAsync();

        var shellScope = await SiteContext.ShellHost.GetScopeAsync(ShellSettings.DefaultShellName);
        SiteContext.HttpContextAccessor.HttpContext = shellScope.ShellContext.CreateHttpContext();

        await shellScope.UsingAsync(async scope =>
        {
            // The recipes of the test project are not shipped.
            var harvesters = scope.ServiceProvider.GetServices<IRecipeHarvester>().Where(harvester => harvester is not TestRecipeHarvester);
            var recipes = await Task.WhenAll(harvesters.Select(harvester => harvester.HarvestRecipesAsync()));

            setupRecipes = await Task.WhenAll(recipes
                .SelectMany(recipe => recipe)
                .Where(recipe => recipe.IsSetupRecipe)

                // The recipes of the Default tenant can't set up the test tenants.
                .Where(recipe => recipe.FeatureId != "OrchardCore.Recipes.Default")
                .DistinctBy(recipe => recipe.Name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(recipe => recipe.Name, StringComparer.Ordinal)
                .Select(CreateSetupRecipeAsync));
        });

        SiteContext.HttpContextAccessor.HttpContext = null;

        return setupRecipes;
    }

    private static async Task<SetupRecipe> CreateSetupRecipeAsync(RecipeDescriptor descriptor)
    {
        await using var stream = descriptor.RecipeFileInfo.CreateReadStream();
        var recipe = await JObject.LoadAsync(stream);

        return new SetupRecipe
        {
            Name = descriptor.Name,

            // The path of the recipes of a module or theme is 'Areas/{Project}/Recipes'.
            Project = Path.GetFileName(Path.GetDirectoryName(descriptor.BasePath)),
            Strings = GetRecipeStrings(recipe).ToHashSet(),
            AdminMenuContexts = GetSteps(recipe, "AdminMenu", "data")
                .Select(menu => AdminMenuDataLocalizationContext.AdminMenu((string)menu["Name"]))
                .ToHashSet(StringComparer.Ordinal),
        };
    }

    /// <summary>
    /// Lists the data strings that a recipe holds, except the texts of the items of its admin menus.
    /// </summary>
    private static IEnumerable<(string Context, string Name)> GetRecipeStrings(JsonObject recipe)
    {
        foreach (var contentType in GetSteps(recipe, "ContentDefinition", "ContentTypes"))
        {
            yield return (ContentTypesDataLocalizationContext.ContentType, (string)contentType["DisplayName"] ?? (string)contentType["Name"]);

            // A part that the content type doesn't rename has the name given by the module of the part.
            foreach (var part in contentType["ContentTypePartDefinitionRecords"]?.AsArray() ?? [])
            {
                var displayName = (string)part["Settings"]?["ContentTypePartSettings"]?["DisplayName"];

                if (!string.IsNullOrEmpty(displayName))
                {
                    yield return (ContentTypesDataLocalizationContext.ContentType, displayName);
                }
            }
        }

        foreach (var contentPart in GetSteps(recipe, "ContentDefinition", "ContentParts"))
        {
            var context = ContentFieldsDataLocalizationContext.ContentField((string)contentPart["Name"]);

            foreach (var field in contentPart["ContentPartFieldDefinitionRecords"]?.AsArray() ?? [])
            {
                yield return (context, (string)field["Settings"]?["ContentPartFieldSettings"]?["DisplayName"] ?? (string)field["Name"]);
            }
        }

        foreach (var adminMenu in GetSteps(recipe, "AdminMenu", "data"))
        {
            yield return (AdminMenuDataLocalizationContext.AdminMenu(), (string)adminMenu["Name"]);
        }
    }

    private static IEnumerable<JsonNode> GetSteps(JsonObject recipe, string stepName, string propertyName)
        => (recipe["steps"]?.AsArray() ?? [])
            .Where(step => string.Equals((string)step["name"], stepName, StringComparison.OrdinalIgnoreCase))
            .SelectMany(step => step[propertyName]?.AsArray() ?? []);

    /// <summary>
    /// Gets the module or theme that creates a data string of a site set up with a recipe, or <c>null</c> when neither
    /// the recipe nor <see cref="s_moduleStrings"/> has the string.
    /// </summary>
    private static string GetProject(SetupRecipe recipe, DataLocalizedString descriptor)
        => recipe.Strings.Contains((descriptor.Context, descriptor.Name)) || recipe.AdminMenuContexts.Contains(descriptor.Context)
            ? recipe.Project
            : s_moduleStrings.GetValueOrDefault((descriptor.Context, descriptor.Name));

    private static async Task<(SetupRecipe Recipe, IEnumerable<DataLocalizedString> Descriptors)> GetDataStringsAsync(SetupRecipe recipe)
    {
        using var context = new SiteContext { RecipeName = recipe.Name };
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

        return (recipe, descriptors);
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

    private static string WriteTemplate(string project, SortedSet<(string Context, string Name)> strings)
    {
        var output = new StringBuilder();
        output.Append("msgid \"\"\nmsgstr \"\"\n");
        output.Append("\"Project-Id-Version: ").Append(project).Append(".DataTranslations\\n\"\n");
        output.Append("\"MIME-Version: 1.0\\n\"\n");
        output.Append("\"Content-Type: text/plain; charset=UTF-8\\n\"\n");
        output.Append("\"Content-Transfer-Encoding: 8bit\\n\"\n");
        output.Append("\"X-OrchardCore-Catalog-Schema: 1\\n\"\n");

        foreach (var (context, name) in strings)
        {
            output.Append('\n');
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

    private static string GetTemplatePath(string root, string project)
    {
        var projectPath = s_projectsPaths
            .Select(path => Path.Combine(root, path, project))
            .FirstOrDefault(Directory.Exists);

        return projectPath is not null
            ? Path.Combine(projectPath, project + TemplateFileSuffix)
            : throw new InvalidOperationException($"The directory of the '{project}' project was not found.");
    }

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

    private sealed class SetupRecipe
    {
        public string Name { get; init; }

        /// <summary>
        /// The module or theme that provides the recipe.
        /// </summary>
        public string Project { get; init; }

        /// <summary>
        /// The data strings that the recipe holds, except the texts of the items of its admin menus.
        /// </summary>
        public HashSet<(string Context, string Name)> Strings { get; init; }

        /// <summary>
        /// The contexts of the texts of the items of the admin menus that the recipe creates.
        /// </summary>
        public HashSet<string> AdminMenuContexts { get; init; }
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
