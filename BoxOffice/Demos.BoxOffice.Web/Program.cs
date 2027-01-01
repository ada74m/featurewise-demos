using Demos;
using Demos.BoxOffice;
using Demos.BoxOffice.Local;
using Demos.BoxOffice.Web;
using Demos.Local;
using Demos.Web;
using Featurewise;

// The box office as an ordinary website: pages of HTML made here, with htmx to answer a form where it is.
// It runs the same features as the UI shell's version does, over facilities in memory, so it's for a laptop
// only. A trial, beside the version in Demos.BoxOffice.Ui.
var builder = WebApplication.CreateBuilder(args);

CommonFacilities.Add(builder.Services, new InMemoryStore(), new InMemoryOutbox(), TimeProvider.System);
Registrations.AddFacilities(builder.Services);

// The features a visitor can invoke, each with its rule.
builder.Services.AddFeatures(Service.Id, features => features
    .RegisterFeature<Performances, AnySignedInCaller<Performances.Args>>()
    .RegisterFeature<YourTickets, AnySignedInCaller<YourTickets.Args>>()
    .RegisterFeature<BuySeats, AnySignedInCaller<BuySeats.Args>>()
    .RegisterFeature<JoinReturnsQueue, AnySignedInCaller<JoinReturnsQueue.Args>>()
    .RegisterFeature<CancelPerformance, StaffOnly<CancelPerformance.Args>>()
    .RegisterFeature<ReleaseHouseSeats, StaffOnly<ReleaseHouseSeats.Args>>()
    .RegisterFeature<ResetDemo, AnySignedInCaller<ResetDemo.Args>>());
Website.Add(builder, Service.Id, home: "performances", typeof(Program).Assembly, WaysOn.After);

var app = builder.Build();

// Every feature's address. A command is posted to its name.
var boxOffice = Website.Use(app);
boxOffice.MapQuery<Performances>("performances");
boxOffice.MapQuery<YourTickets>("your-tickets");
boxOffice.MapCommand<BuySeats>();
boxOffice.MapCommand<JoinReturnsQueue>();
boxOffice.MapCommand<CancelPerformance>();
boxOffice.MapCommand<ReleaseHouseSeats>();
boxOffice.MapCommand<ResetDemo>();

app.Run();

// Lets the tests start the website.
public partial class Program;
