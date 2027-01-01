using Featurewise;

namespace Demos.Web;

// What follows a result that needs no page of its own: what to say, and where to go next, by a link the
// result offers.
public record WayOn(string Message, Link Next);
