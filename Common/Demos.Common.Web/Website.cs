using System.Reflection;
using System.Text.Json;
using Featurewise;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;

namespace Demos.Web;

// A demo as an ordinary website: what's particular to it, and how it's set up. The demo registers its
// features and facilities, adds its website, and maps an address to each feature.
public class Website(string service, string home, Assembly templates, Func<object, WayOn?> wayOn, Website.Description description)
{
    // What the website takes from demo.json.
    public record Description(string Title, IReadOnlyList<Persona> Personas);

    public string Service => service;

    public string Title => description.Title;

    // The first page's address.
    public string Home => $"/{service}/{home}";

    public Personas Personas { get; } = new(description.Personas);

    public TemplateFinder Templates { get; } = new(templates);

    public WayOn? WayOnAfter(object result) => wayOn(result);

    // The templates are the components in the demo's own assembly.
    public static void Add(WebApplicationBuilder builder, string service, string home, Assembly templates, Func<object, WayOn?> wayOn)
    {
        var description = JsonSerializer.Deserialize<Description>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "demo.json")), JsonSerializerOptions.Web)!;
        builder.Services.AddSingleton(new Website(service, home, templates, wayOn, description));

        builder.Services.AddSingleton(provider => provider.GetRequiredService<Features>().ConfigureJson(new JsonSerializerOptions()));
        builder.Services.AddSingleton<Links>();
        builder.Services.AddSingleton<SentForms>();
        builder.Services.AddRazorComponents();
        builder.Services.AddAntiforgery();
        // A bad form is answered with a page, in development too, where ASP.NET would otherwise throw.
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        // Two demos on one laptop share its cookies, whatever their ports, so each names its own.
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options => options.Cookie.Name = $"{service}-persona");
        // ASP.NET adds its own authorization step once it sees Featurewise's rules, and the step needs this.
        builder.Services.AddAuthorization();
        // This project's stylesheets and htmx, wherever the website is run from.
        builder.WebHost.UseStaticWebAssets();
    }

    // Puts the website's own steps and pages in place, and returns the group to map the features in.
    public static RouteGroupBuilder Use(WebApplication app)
    {
        var website = app.Services.GetRequiredService<Website>();
        app.Use(ResponseHeaders.Add);
        app.UseExceptionHandler(new ExceptionHandlerOptions { ExceptionHandler = http => Pages.Problem(StatusCodes.Status500InternalServerError).ExecuteAsync(http) });
        app.UseStatusCodePages(context => Pages.Problem(context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext));
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAntiforgery();

        app.MapGet("/", () => Results.LocalRedirect(website.Home));
        app.MapPersonas();
        return app.MapGroup($"/{website.Service}");
    }
}
