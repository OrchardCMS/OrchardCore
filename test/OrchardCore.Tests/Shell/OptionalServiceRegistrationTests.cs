using System.Reflection;
using System.Reflection.Emit;
using OrchardCore.Modules;
using OrchardCore.Modules.Manifest;
using OrchardCore.Recipes.Events;
using IStartup = OrchardCore.Modules.IStartup;
using ManifestFeatureAttribute = OrchardCore.Modules.Manifest.FeatureAttribute;
using StartupFeatureAttribute = OrchardCore.Modules.FeatureAttribute;

namespace OrchardCore.Tests.Shell;

public class OptionalServiceRegistrationTests
{
    private const string RecipesFeature = "OrchardCore.Recipes.Core";
    private const string DeploymentFeature = "OrchardCore.Deployment";

    // The registration methods, and the feature consuming what they register.
    private static readonly Dictionary<string, string> s_registrations = new()
    {
        ["AddRecipeExecutionStep"] = RecipesFeature,
        ["AddDeployment"] = DeploymentFeature,
        ["AddDeploymentWithoutSource"] = DeploymentFeature,
        ["AddDeploymentTargetHandler"] = DeploymentFeature,
        ["AddSiteSettingsPropertyDeploymentStep"] = DeploymentFeature,
    };

    // The services without a registration method of their own, and the feature consuming them.
    private static readonly Dictionary<Type, string> s_services = new()
    {
        [typeof(IRecipeEventHandler)] = RecipesFeature,
    };

    private static readonly Dictionary<short, OpCode> s_opCodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null))
        .ToDictionary(opCode => opCode.Value);

    [Fact]
    public void ConfigureServices_RecipeAndDeploymentServices_AreRegisteredOnlyWhenTheirFeaturesAreEnabled()
    {
        var assemblies = GetModuleAssemblies().ToArray();
        var dependencies = GetFeatureDependencies(assemblies);
        var checkedFeatures = new HashSet<string>();
        var violations = new List<string>();

        foreach (var assembly in assemblies)
        {
            foreach (var type in assembly.GetExportedTypes().Where(type => !type.IsAbstract && typeof(IStartup).IsAssignableFrom(type)))
            {
                // A startup without a '[Feature]' attribute belongs to the feature named like its module.
                var ownFeature = type.GetCustomAttribute<StartupFeatureAttribute>(false)?.FeatureName ?? assembly.GetName().Name;

                // The features that are enabled whenever the startup runs.
                var enabledFeatures = GetWithDependencies(
                    RequireFeaturesAttribute.GetRequiredFeatureNamesForType(type).Append(ownFeature),
                    dependencies);

                foreach (var consumingFeature in GetConsumingFeatures(type))
                {
                    checkedFeatures.Add(consumingFeature);

                    if (!enabledFeatures.Contains(consumingFeature))
                    {
                        violations.Add($"{type.FullName} must be decorated with [RequireFeatures(\"{consumingFeature}\")]");
                    }
                }
            }
        }

        // Guards against the scan silently finding nothing.
        Assert.Equal([DeploymentFeature, RecipesFeature], checkedFeatures.Order(StringComparer.Ordinal));
        Assert.True(violations.Count == 0, string.Join('\n', violations));
    }

    private static IEnumerable<Assembly> GetModuleAssemblies()
        => Directory.GetFiles(AppContext.BaseDirectory, "*.dll")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => name.StartsWith("OrchardCore.", StringComparison.Ordinal) || name.StartsWith("The", StringComparison.Ordinal))
            .Select(name => Assembly.Load(new AssemblyName(name)))
            .Where(assembly => assembly.GetCustomAttributes<ModuleAttribute>().Any());

    private static Dictionary<string, string[]> GetFeatureDependencies(IEnumerable<Assembly> assemblies)
    {
        var dependencies = new Dictionary<string, string[]>();

        foreach (var assembly in assemblies)
        {
            var features = assembly.GetCustomAttributes<ManifestFeatureAttribute>()
                .Where(feature => feature is not ModuleAttribute)
                .ToArray();

            if (features.Length == 0)
            {
                // A module without explicit features is itself the only feature.
                dependencies[assembly.GetName().Name] = assembly.GetCustomAttributes<ModuleAttribute>().First().Dependencies;

                continue;
            }

            foreach (var feature in features)
            {
                dependencies[feature.Id] = feature.Dependencies;
            }
        }

        return dependencies;
    }

    private static HashSet<string> GetWithDependencies(IEnumerable<string> featureIds, Dictionary<string, string[]> dependencies)
    {
        var result = new HashSet<string>();
        var pending = new Stack<string>(featureIds);

        while (pending.TryPop(out var featureId))
        {
            if (result.Add(featureId) && dependencies.TryGetValue(featureId, out var featureDependencies))
            {
                foreach (var dependency in featureDependencies)
                {
                    pending.Push(dependency);
                }
            }
        }

        return result;
    }

    private static IEnumerable<string> GetConsumingFeatures(Type startupType)
    {
        const BindingFlags declaredMethods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        return startupType.GetMethods(declaredMethods)
            .SelectMany(GetCalledMethods)
            .SelectMany(GetRegistrationFeatures)
            .Distinct();
    }

    private static IEnumerable<string> GetRegistrationFeatures(MethodBase method)
    {
        if (s_registrations.TryGetValue(method.Name, out var feature))
        {
            yield return feature;
        }

        // The service type of a generic registration, such as 'AddTransient<TService, TImplementation>()'.
        if (method.IsGenericMethod && s_services.TryGetValue(method.GetGenericArguments()[0], out var serviceFeature))
        {
            yield return serviceFeature;
        }
    }

    private static IEnumerable<MethodBase> GetCalledMethods(MethodInfo method)
    {
        var il = method.GetMethodBody()?.GetILAsByteArray() ?? [];
        var offset = 0;

        while (offset < il.Length)
        {
            short value = il[offset++];

            // Two-byte opcodes are prefixed with 0xFE.
            if (value == 0xFE)
            {
                value = unchecked((short)(0xFE00 | il[offset++]));
            }

            var operandType = s_opCodes[value].OperandType;

            if (operandType == OperandType.InlineMethod)
            {
                yield return method.Module.ResolveMethod(
                    BitConverter.ToInt32(il, offset),
                    method.DeclaringType.GetGenericArguments(),
                    method.GetGenericArguments());
            }

            offset += operandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, offset)),
                _ => 4,
            };
        }
    }
}
