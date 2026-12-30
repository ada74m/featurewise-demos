using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Demos.Web;

// Where a visitor's choice of persona is sent.
public static class PersonaEndpoints
{
    public static void MapPersonas(this IEndpointRouteBuilder app) =>
        app.MapPost("/personas/{id}", async (HttpContext http, string id, IFormCollection form, Website website) =>
        {
            if (website.Personas.Find(id) is not { } caller)
                return Pages.Problem(StatusCodes.Status404NotFound);

            await http.SignInAsync(caller);
            // Only to a page of this website, whatever the form says.
            var returnTo = form["returnTo"].ToString();
            return Results.LocalRedirect(RedirectHttpResult.IsLocalUrl(returnTo) ? returnTo : website.Home);
        });
}
