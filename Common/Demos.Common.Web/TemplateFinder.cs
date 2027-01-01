using System.Reflection;

namespace Demos.Web;

// Finds a result's template: the component that inherits Template of the result's own type. Adding one is
// all it takes to use it.
public class TemplateFinder(Assembly assembly)
{
    // Two templates for one result would make this throw.
    private readonly Dictionary<Type, Type> _templates = assembly.GetTypes()
        .Where(type => type.BaseType is { IsGenericType: true } parent && parent.GetGenericTypeDefinition() == typeof(Template<>))
        .ToDictionary(type => type.BaseType!.GetGenericArguments()[0]);

    public Type? For(object result) => _templates.GetValueOrDefault(result.GetType());
}
