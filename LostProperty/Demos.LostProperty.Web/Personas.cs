using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Demos.LostProperty.Web;

// Who a visitor can be, from demo.json. A visitor becomes one by choosing it, with no password, and an
// encrypted cookie remembers which. A real website would sign people in here and keep the rest.
public class Personas(IReadOnlyList<Personas.Persona> all)
{
    public const string Home = $"/{Service.Id}/unclaimed-items";

    public record Persona(string Id, string Label, IReadOnlyList<string>? Groups = null);

    private record Demo(IReadOnlyList<Persona> Personas);

    public IReadOnlyList<Persona> All => all;

    public static Personas Read(string path) =>
        new(JsonSerializer.Deserialize<Demo>(File.ReadAllText(path), JsonSerializerOptions.Web)!.Personas);

    // The caller the features see: the persona's id is its name, and its groups are its roles.
    public ClaimsPrincipal? Find(string id) =>
        all.FirstOrDefault(persona => persona.Id == id) is { } persona
            ? new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, persona.Id), .. (persona.Groups ?? []).Select(group => new Claim(ClaimTypes.Role, group))],
                authenticationType: "persona"))
            : null;
}

public static class PersonaEndpoints
{
    public static void MapPersonas(this IEndpointRouteBuilder app) =>
        app.MapPost("/personas/{id}", async (HttpContext http, string id, IFormCollection form, Personas personas) =>
        {
            if (personas.Find(id) is not { } caller)
                return Pages.Problem(StatusCodes.Status404NotFound);

            await http.SignInAsync(caller);
            // Only to a page of this website, whatever the form says.
            var returnTo = form["returnTo"].ToString();
            return Results.LocalRedirect(RedirectHttpResult.IsLocalUrl(returnTo) ? returnTo : Personas.Home);
        });
}
