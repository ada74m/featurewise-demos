namespace Demos.Web;

// Someone a visitor can be, as demo.json describes them.
public record Persona(string Id, string Label, IReadOnlyList<string>? Groups = null);
