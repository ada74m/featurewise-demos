using Demos;
using Demos.Local;
using Demos.LostProperty;
using Demos.LostProperty.Local;
using Demos.LostProperty.Web;
using Demos.Web;
using Featurewise;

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
Website.Add(builder, Service.Id, home: "unclaimed-items", typeof(Program).Assembly, WaysOn.After);

var app = builder.Build();

// Every feature's address. A query without one of its own gets its name, with its arguments in the query
// string; a command is posted to its name. The asterisks let a station's name have a slash in it.
var office = Website.Use(app);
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
