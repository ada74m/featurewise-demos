using System.Text.Json;
using Featurewise;
using Microsoft.Extensions.Primitives;

namespace Demos.LostProperty.Web;

// How a request becomes an invocation: GET for a query, which a browser may repeat, and POST for a command,
// which it doesn't. Both read the link's arguments, invoke it as the caller, and answer with a page, the same
// one whether htmx or the browser asked.
public static class FeatureEndpoints
{
    // Each endpoint is named after its feature, so an address can be made from a link; see Links.
    public static void MapQuery<TFeature>(this RouteGroupBuilder group, string? address = null) where TFeature : IFeature
    {
        var feature = NameOf<TFeature>(group, FeatureFamily.Query);
        var handler = (HttpContext http) => Invoke(http, feature, http.Request.Query.Concat(
            http.Request.RouteValues.Select(value => KeyValuePair.Create(value.Key, new StringValues(value.Value?.ToString())))));
        group.MapGet(address ?? feature, (Delegate)handler).WithName(feature);
    }

    // Taking the form as a parameter makes ASP.NET refuse one without its antiforgery token.
    public static void MapCommand<TFeature>(this RouteGroupBuilder group) where TFeature : IFeature
    {
        var feature = NameOf<TFeature>(group, FeatureFamily.Command);
        group.MapPost(feature, (HttpContext http, IFormCollection form) => Invoke(http, feature, form)).WithName(feature);
    }

    private static async Task<IResult> Invoke(HttpContext http, string feature, IEnumerable<KeyValuePair<string, StringValues>> arguments)
    {
        Link link;
        try
        {
            link = http.RequestServices.GetRequiredService<Links>().Read(feature, arguments);
        }
        catch (JsonException)
        {
            return Pages.Problem(StatusCodes.Status400BadRequest);
        }

        object? result;
        try
        {
            result = await http.RequestServices.GetRequiredService<Features>().Invoke(link, http.User, http.RequestAborted);
        }
        catch (InvocationDeniedException denied)
        {
            return denied.CallerAuthenticated ? Pages.Problem(StatusCodes.Status403Forbidden) : Pages.WhoAreYou();
        }

        // Some results only say that something is done, and lead on. The browser is sent there, so reloading
        // the page doesn't do it again.
        if (WayOn.After(result!) is { } on)
        {
            Notice.Leave(http, on.Message);
            return Results.LocalRedirect(http.RequestServices.GetRequiredService<Links>().AddressOf(on.Next)!);
        }

        return Pages.Result(http, feature, result!);
    }

    // A command mapped as a query could be invoked by following an anchor, so a mistake stops the website starting.
    private static string NameOf<TFeature>(IEndpointRouteBuilder group, FeatureFamily family)
    {
        var feature = typeof(TFeature).Name;
        var actual = group.ServiceProvider.GetRequiredService<Features>().FamilyOf($"{Service.Id}/{feature}");
        return actual == family ? feature : throw new InvalidOperationException($"{feature} is mapped as a {family}, but it's {actual?.ToString() ?? "not registered"}");
    }
}
