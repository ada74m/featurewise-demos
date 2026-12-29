namespace Demos.LostProperty.Web;

// A message for the next page to show, once, carried there by a cookie.
public static class Notice
{
    private const string Cookie = "notice";

    public static void Leave(HttpContext http, string message) =>
        http.Response.Cookies.Append(Cookie, message, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = http.Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(1)
        });

    public static string? Take(HttpContext http)
    {
        if (http.Request.Cookies[Cookie] is not { } message)
            return null;
        http.Response.Cookies.Delete(Cookie);
        return message;
    }
}
