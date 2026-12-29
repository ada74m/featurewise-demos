namespace Demos.LostProperty.Web;

// Finds a result's template: the component that inherits Template of the result's own type. Adding one is
// all it takes to use it.
public static class TemplateFinder
{
    // Two templates for one result would make this throw.
    private static readonly Dictionary<Type, Type> Templates = typeof(TemplateFinder).Assembly.GetTypes()
        .Where(type => type.BaseType is { IsGenericType: true } parent && parent.GetGenericTypeDefinition() == typeof(Template<>))
        .ToDictionary(type => type.BaseType!.GetGenericArguments()[0]);

    public static Type? For(object result) => Templates.GetValueOrDefault(result.GetType());
}
