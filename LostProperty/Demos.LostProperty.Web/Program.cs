using System.Text.Json;
using Demos;
using Demos.Local;
using Demos.LostProperty;
using Demos.LostProperty.Local;
using Demos.LostProperty.Web;
using Featurewise;
using Microsoft.AspNetCore.Authentication.Cookies;

// The lost property office as an ordinary website: pages of HTML made here, and no JavaScript of its own.
// It runs the same features as the UI shell's version does, over facilities in memory, so it's for a laptop
// only. A trial, beside the version in Demos.LostProperty.Ui.
var builder = WebApplication.CreateBuilder(args);

// The website and the workers share one store and one outbox, as the functions share a table on AWS.
var store = new InMemoryStore();
var outbox = new InMemoryOutbox();
CommonFacilities.Add(builder.Services, store, outbox, TimeProvider.System);
Registrations.AddFacilities(builder.Services);
builder.Services.AddHostedService(_ => new LocalWorkers(store, outbox));

// The features a visitor can invoke, each with its rule, and the worker that HandInItem queues links to.
builder.Services.AddFeatures(Service.Id, features => features
    .RegisterFeature<UnclaimedItems, AnySignedInCaller<UnclaimedItems.Args>>()
    .RegisterFeature<ItemsFoundAt, AnySignedInCaller<ItemsFoundAt.Args>>()
    .RegisterFeature<DonatedToCharity, AnySignedInCaller<DonatedToCharity.Args>>()
    .RegisterFeature<YourLostReports, AnySignedInCaller<YourLostReports.Args>>()
    .RegisterFeature<HandInItem, HandInItem.Rule>()
    .RegisterFeature<ReportLostItem, AnySignedInCaller<ReportLostItem.Args>>()
    .RegisterFeature<ClaimItem, AnySignedInCaller<ClaimItem.Args>>()
    .RegisterFeature<ResetDemo, AnySignedInCaller<ResetDemo.Args>>()
    .RegisterLinksTo<HandleItemHandedIn>());
builder.Services.AddSingleton(provider => provider.GetRequiredService<Features>().ConfigureJson(new JsonSerializerOptions()));

builder.Services.AddSingleton<Links>();
builder.Services.AddSingleton(Personas.Read(Path.Combine(AppContext.BaseDirectory, "demo.json")));
builder.Services.AddRazorComponents();
builder.Services.AddAntiforgery();
// A bad form is answered with a page, in development too, where ASP.NET would otherwise throw.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
// ASP.NET adds its own authorization step once it sees Featurewise's rules, and the step needs this.
builder.Services.AddAuthorization();

var app = builder.Build();

app.Use(ResponseHeaders.Add);
app.UseExceptionHandler(new ExceptionHandlerOptions { ExceptionHandler = http => Pages.Problem(StatusCodes.Status500InternalServerError).ExecuteAsync(http) });
app.UseStatusCodePages(context => Pages.Problem(context.HttpContext.Response.StatusCode).ExecuteAsync(context.HttpContext));
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAntiforgery();

app.MapGet("/", () => Results.LocalRedirect(Personas.Home));
app.MapPersonas();

// Every feature's address. A query without one of its own gets its name, with its arguments in the query
// string; a command is posted to its name. The asterisks let a station's name have a slash in it.
var office = app.MapGroup($"/{Service.Id}");
office.MapQuery<UnclaimedItems>("unclaimed-items");
office.MapQuery<ItemsFoundAt>("found-at/{**Station}");
office.MapQuery<YourLostReports>("your-reports");
office.MapQuery<DonatedToCharity>();
office.MapCommand<HandInItem>();
office.MapCommand<ReportLostItem>();
office.MapCommand<ClaimItem>();
office.MapCommand<ResetDemo>();

app.Run();

// Lets the tests start the website.
public partial class Program;
