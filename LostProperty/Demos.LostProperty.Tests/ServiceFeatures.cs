using System.Text.Json;
using Demos.Testing;
using Featurewise;
using Microsoft.Extensions.DependencyInjection;

namespace Demos.LostProperty.Tests;

// A standalone Features over the fakes, with every one of the office's features, for testing them without
// an entrypoint.
public static class ServiceFeatures
{
    public static Features Over(ITestFacilities fakes)
    {
        var features = new Features(Service.Id)
            .RegisterFeature<UnclaimedItems, AnySignedInCaller<UnclaimedItems.Args>>()
            .RegisterFeature<ItemsFoundAt, AnySignedInCaller<ItemsFoundAt.Args>>()
            .RegisterFeature<DonatedToCharity, AnySignedInCaller<DonatedToCharity.Args>>()
            .RegisterFeature<YourLostReports, AnySignedInCaller<YourLostReports.Args>>()
            .RegisterFeature<HandInItem, HandInItem.Rule>()
            .RegisterFeature<ReportLostItem, AnySignedInCaller<ReportLostItem.Args>>()
            .RegisterFeature<ClaimItem, AnySignedInCaller<ClaimItem.Args>>()
            .RegisterFeature<ResetDemo, AnySignedInCaller<ResetDemo.Args>>()
            .RegisterFeature<HandleItemHandedIn, AnySystemCaller<HandleItemHandedIn.Args>>()
            .RegisterFeature<HandleCharityCollectionDue, AnySystemCaller<HandleCharityCollectionDue.Args>>();

        // Links are written with the options an entrypoint registers, as the work queue writes them.
        var json = features.ConfigureJson(new JsonSerializerOptions());
        return features
            .RegisterDependencies(services => services.AddSingleton(json))
            .RegisterDependencies(fakes.Register)
            .Build();
    }
}
