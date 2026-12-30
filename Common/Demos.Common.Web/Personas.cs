using System.Security.Claims;

namespace Demos.Web;

// Who a visitor can be. A visitor becomes one by choosing it, with no password, and an encrypted cookie
// remembers which. A real website would sign people in here and keep the rest.
public class Personas(IReadOnlyList<Persona> all)
{
    public IReadOnlyList<Persona> All => all;

    // The caller the features see: the persona's id is its name, and its groups are its roles.
    public ClaimsPrincipal? Find(string id) =>
        all.FirstOrDefault(persona => persona.Id == id) is { } persona
            ? new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, persona.Id), .. (persona.Groups ?? []).Select(group => new Claim(ClaimTypes.Role, group))],
                authenticationType: "persona"))
            : null;
}
