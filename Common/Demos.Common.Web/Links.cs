using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Featurewise;
using Microsoft.Extensions.Primitives;

namespace Demos.Web;

// Links as HTML carries them: an address, and arguments as text, in the address for a query and in a form's
// fields for a command. Everything goes through a link's JSON, so one arrives under the same checks as it
// would at any other entrypoint.
public class Links(Features features, JsonSerializerOptions json, LinkGenerator addresses)
{
    // What made a link. A form carries it, so the invocation it leads to is traced to its cause, and an
    // address leaves it out, so the same page always has the same one.
    private const string CausedBy = nameof(Link.CausedBy);

    private readonly JsonSerializerOptions _reading = new(json) { NumberHandling = JsonNumberHandling.AllowReadingFromString };

    // Where a link is followed: a query's address, its arguments included, or where a command is posted.
    // ASP.NET makes it from the route, and puts any argument the route doesn't mention in the query string.
    public string? AddressOf(Link link) => AddressOf(ToJson(link));

    public string? AddressOf(JsonObject link)
    {
        var (family, feature) = NameIn(link)!.Value;
        var arguments = family == FeatureFamily.Query
            ? ArgumentsOf(link).Where(argument => argument.Key != CausedBy && argument.Value is not null)
            : [];
        return addresses.GetPathByName(feature, new RouteValueDictionary(arguments.Select(
            argument => KeyValuePair.Create(argument.Key, (object?)argument.Value))));
    }

    public static IReadOnlyList<KeyValuePair<string, string?>> ArgumentsOf(JsonObject link) =>
        link.Where(property => !property.Key.StartsWith('$'))
            .Select(property => KeyValuePair.Create(property.Key, property.Value?.ToString()))
            .ToList();

    // The family and the feature that a link's JSON names, or null if the JSON isn't a link's.
    public static (FeatureFamily Family, string Feature)? NameIn(JsonObject json)
    {
        foreach (var family in Enum.GetValues<FeatureFamily>())
        {
            if (json[Features.FeatureProperty(family)]?.GetValue<string>() is { } name)
                return (family, name[(name.IndexOf('/') + 1)..]);
        }
        return null;
    }

    // The link to a feature that a request's arguments make. The address names the feature, and nothing
    // among the arguments can name another. HTML has only text, so a number is read from it, and a field left
    // blank is an argument not given, unless the argument is text itself.
    public Link Read(Type feature, IEnumerable<KeyValuePair<string, StringValues>> arguments)
    {
        var qualified = $"{features.Service}/{feature.Name}";
        var link = feature.BaseType!.GetGenericArguments()[0];
        var types = json.GetTypeInfo(link).Properties.ToDictionary(property => property.Name, property => property.PropertyType);
        var given = new JsonObject { [Features.FeatureProperty(features.FamilyOf(qualified)!.Value)] = qualified };
        foreach (var (name, values) in arguments.Where(argument => !argument.Key.StartsWith('$')))
        {
            if (values.Count != 1 || given.ContainsKey(name))
                throw new JsonException($"{name} is given more than once");
            if (values[0] != "" || types.GetValueOrDefault(name) == typeof(string))
                given.Add(name, values[0]);
        }
        return given.Deserialize<Link>(_reading)!;
    }

    public JsonObject ToJson(Link link) => JsonSerializer.SerializeToNode(link, json)!.AsObject();
}
