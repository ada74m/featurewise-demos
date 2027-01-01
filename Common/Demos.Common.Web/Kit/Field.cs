namespace Demos.Web.Kit;

// One of a link's arguments for a visitor to fill in, and what to call it on the page. The type and the least
// value are HTML's, as for a number of at least 1.
public record Field(string Name, string Label, string Type = "text", int? Min = null);
