using Microsoft.AspNetCore.Http.HttpResults;

namespace Demos.Web;

// The pages the website answers with: a feature's result, or something that stopped it having one.
public static class Pages
{
    // A result in its own template, if it has one, or else in the generic one.
    public static IResult Result(HttpContext http, string feature, object result)
    {
        var notice = Notice.Take(http);
        return http.RequestServices.GetRequiredService<Website>().Templates.For(result) is { } template
            ? Page(template, new() { ["Result"] = result }, notice: notice)
            : Page(typeof(Kit.Generic), new() { ["Feature"] = feature, ["Result"] = result }, notice: notice);
    }

    public static IResult WhoAreYou() => Page(typeof(WhoAreYou), [], StatusCodes.Status401Unauthorized);

    public static IResult Problem(int status) => Page(typeof(Problem), new() { ["Status"] = status }, status);

    private static RazorComponentResult Page(
        Type content, Dictionary<string, object?> parameters, int status = StatusCodes.Status200OK, string? notice = null) =>
        new RazorComponentResult<Layout>(new Dictionary<string, object?>
        {
            [nameof(Layout.Content)] = content,
            [nameof(Layout.Parameters)] = parameters,
            [nameof(Layout.Notice)] = notice
        }) { StatusCode = status };
}
