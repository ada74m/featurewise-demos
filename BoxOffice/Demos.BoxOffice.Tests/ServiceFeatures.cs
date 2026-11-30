using System.Text.Json;
using Demos.Testing;
using Featurewise;
using Microsoft.Extensions.DependencyInjection;

namespace Demos.BoxOffice.Tests;

// A standalone Features over the fakes, with every one of the box office's features, for testing them
// without an entrypoint.
public static class ServiceFeatures
{
    public static Features Over(ITestFacilities fakes)
    {
        var features = new Features(Service.Id)
            .RegisterFeature<ResetDemo, AnySignedInCaller<ResetDemo.Args>>()
            .RegisterFeature<Performances, AnySignedInCaller<Performances.Args>>()
            .RegisterFeature<YourTickets, AnySignedInCaller<YourTickets.Args>>()
            .RegisterFeature<BuySeats, AnySignedInCaller<BuySeats.Args>>()
            .RegisterFeature<JoinReturnsQueue, AnySignedInCaller<JoinReturnsQueue.Args>>()
            .RegisterFeature<CancelPerformance, StaffOnly<CancelPerformance.Args>>()
            .RegisterFeature<ReleaseHouseSeats, StaffOnly<ReleaseHouseSeats.Args>>();

        // Links are written with the options an entrypoint registers, as the work queue writes them.
        var json = features.ConfigureJson(new JsonSerializerOptions());
        return features
            .RegisterDependencies(services => services.AddSingleton(json))
            .RegisterDependencies(fakes.Register)
            .Build();
    }
}
