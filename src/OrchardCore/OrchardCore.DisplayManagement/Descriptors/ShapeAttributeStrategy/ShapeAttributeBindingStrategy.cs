using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Environment.Extensions;

namespace OrchardCore.DisplayManagement.Descriptors.ShapeAttributeStrategy;

public class ShapeAttributeBindingStrategy : ShapeTableProvider, IShapeTableHarvester
{
    private static readonly MethodInfo s_createInstanceDelegate = typeof(ShapeAttributeBindingStrategy)
        .GetMethod(nameof(CreateInstanceDelegate), BindingFlags.NonPublic | BindingFlags.Static);

    private readonly ITypeFeatureProvider _typeFeatureProvider;
    private readonly IEnumerable<IShapeAttributeProvider> _shapeProviders;

    public ShapeAttributeBindingStrategy(
        ITypeFeatureProvider typeFeatureProvider,
        IEnumerable<IShapeAttributeProvider> shapeProviders)
    {
        _typeFeatureProvider = typeFeatureProvider;
        _shapeProviders = shapeProviders;
    }

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        var shapeAttributeOccurrences = new List<ShapeAttributeOccurrence>();

        foreach (var shapeProvider in _shapeProviders)
        {
            var serviceType = shapeProvider.GetType();

            foreach (var method in serviceType.GetMethods())
            {
                var customAttributes = method.GetCustomAttributes(typeof(ShapeAttribute), false).OfType<ShapeAttribute>();
                foreach (var customAttribute in customAttributes)
                {
                    shapeAttributeOccurrences.Add(new ShapeAttributeOccurrence(customAttribute, method, serviceType));
                }
            }
        }

        foreach (var occurrence in shapeAttributeOccurrences)
        {
            var shapeType = occurrence.ShapeAttribute.ShapeType ?? occurrence.MethodInfo.Name;
            var bindingSource = occurrence.MethodInfo.DeclaringType.FullName + "::" + occurrence.MethodInfo.Name;
            var bindingDelegate = CreateDelegate(occurrence);

            foreach (var feature in _typeFeatureProvider.GetFeaturesForDependency(occurrence.ServiceType))
            {
                builder.Describe(shapeType)
                    .From(feature)
                    .BoundAs(bindingSource, bindingDelegate);
            }
        }

        return ValueTask.CompletedTask;
    }

    private static Func<ShapeRenderContext, ValueTask> CreateDelegate(ShapeAttributeOccurrence occurrence)
    {
        var method = occurrence.MethodInfo;
        var parameters = method.GetParameters();

        if (parameters.Length != 1 || parameters[0].ParameterType != typeof(ShapeRenderContext) || method.ReturnType != typeof(ValueTask))
        {
            throw new InvalidOperationException(
                $"The method '{method.DeclaringType.FullName}.{method.Name}' has a '[Shape]' attribute, so its signature must be " +
                $"'{nameof(ValueTask)} {method.Name}({nameof(ShapeRenderContext)} context)'.");
        }

        if (method.IsStatic)
        {
            return method.CreateDelegate<Func<ShapeRenderContext, ValueTask>>();
        }

        // An open delegate, called with the provider of the scope that renders the shape.
        var render = (Func<object, ShapeRenderContext, ValueTask>)s_createInstanceDelegate
            .MakeGenericMethod(method.DeclaringType)
            .Invoke(null, [method]);

        var serviceType = occurrence.ServiceType;

        return context => render(context.Services.GetRequiredService(serviceType), context);
    }

    private static Func<object, ShapeRenderContext, ValueTask> CreateInstanceDelegate<TProvider>(MethodInfo method)
    {
        var render = method.CreateDelegate<Func<TProvider, ShapeRenderContext, ValueTask>>();

        return (provider, context) => render((TProvider)provider, context);
    }
}
