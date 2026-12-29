namespace Demos.LostProperty.Web;

// What every response tells the browser, error pages included, which is why it's added as the response starts.
public static class ResponseHeaders
{
    public static Task Add(HttpContext http, RequestDelegate next)
    {
        http.Response.OnStarting(() =>
        {
            // Run scripts, load styles and send forms only from and to this website, and never inline ones, so
            // text that got into a page as HTML couldn't run as a script. What keeps it out is Razor, which
            // escapes every value.
            http.Response.Headers.ContentSecurityPolicy =
                "default-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
            http.Response.Headers.XContentTypeOptions = "nosniff";

            // What answers a form has no address, so htmx leaves the last page's in the address bar.
            if (HttpMethods.IsPost(http.Request.Method))
                http.Response.Headers["HX-Push-Url"] = "false";
            return Task.CompletedTask;
        });
        return next(http);
    }
}
