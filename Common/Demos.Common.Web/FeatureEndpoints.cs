using System.Text.Json;
using Featurewise;
using Microsoft.Extensions.Primitives;

namespace Demos.Web;

// How a request becomes an invocation: GET for a query, which a browser may repeat, and POST for a command,
// which it doesn't. Both read the link's arguments, invoke it as the caller, and answer with a page, the same
// one whether htmx or the browser asked.
public static class FeatureEndpoints
{
    // Each endpoint is named after its feature, so an address can be made from a link; see Links.
    public static void MapQuery<TFeature>(this RouteGroupBuilder group, string? address = null) where TFeature : IFeature
    {
        var feature = NameOf<TFeature>(group, FeatureFamily.Query);
        var handler = (HttpContext http) => Answer(http, feature, async () =>
        {
            var arguments = http.Request.Query.Concat(
                http.Request.RouteValues.Select(value => KeyValuePair.Create(value.Key, new StringValues(value.Value?.ToString()))));
            return await Service<Features>(http).Invoke(Service<Links>(http).Read(typeof(TFeature), arguments), http.User, http.RequestAborted);
        });
        group.MapGet(address ?? feature, (Delegate)handler).WithName(feature);
    }

    // Taking the form as a parameter makes ASP.NET refuse one without its antiforgery token. A command isn't
    // abandoned when the browser stops waiting, as it does for the first click of two, since the second click
    // is waiting for the same answer.
    public static void MapCommand<TFeature>(this RouteGroupBuilder group) where TFeature : IFeature
    {
        var feature = NameOf<TFeature>(group, FeatureFamily.Command);
        group.MapPost(feature, (HttpContext http, IFormCollection form) => Answer(http, feature, () =>
        {
            var link = Service<Links>(http).Read(typeof(TFeature), form.Where(field => field.Key != SentForms.KeyField));
            var id = SentForms.IdOf(http, form);
            var features = Service<Features>(http);
            return id is null
                ? features.Invoke(link, http.User, CancellationToken.None)
                : Service<SentForms>(http).Once(id, () => features.Invoke(link, http.User, id, CancellationToken.None));
        })).WithName(feature);
    }

    private static async Task<IResult> Answer(HttpContext http, string feature, Func<Task<object?>> invoke)
    {
        object result;
        try
        {
            result = (await invoke())!;
        }
        catch (JsonException)
        {
            return Pages.Problem(StatusCodes.Status400BadRequest);
        }
        catch (InvocationDeniedException denied)
        {
            return denied.CallerAuthenticated ? Pages.Problem(StatusCodes.Status403Forbidden) : Pages.WhoAreYou();
        }

        if (Service<Website>(http).WayOnAfter(result) is { } on)
        {
            Notice.Leave(http, on.Message);
            return GoTo(http, Service<Links>(http).AddressOf(on.Next)!);
        }
        return Pages.Result(http, feature, result);
    }

    // Some results only say that something is done, and lead on. The browser is sent there, so reloading the
    // page doesn't do it again. htmx says which part of a page is waiting for the answer, if it isn't the whole
    // page, and is told to change the whole page instead.
    private static IResult GoTo(HttpContext http, string address)
    {
        if (!http.Request.Headers.ContainsKey("HX-Target"))
            return Results.LocalRedirect(address);
        http.Response.Headers["HX-Location"] = address;
        return Results.Ok();
    }

    // A command mapped as a query could be invoked by following an anchor, so a mistake stops the website starting.
    private static string NameOf<TFeature>(IEndpointRouteBuilder group, FeatureFamily family)
    {
        var feature = typeof(TFeature).Name;
        var features = group.ServiceProvider.GetRequiredService<Features>();
        var actual = features.FamilyOf($"{features.Service}/{feature}");
        return actual == family ? feature : throw new InvalidOperationException($"{feature} is mapped as a {family}, but it's {actual?.ToString() ?? "not registered"}");
    }

    private static T Service<T>(HttpContext http) where T : notnull => http.RequestServices.GetRequiredService<T>();
}
