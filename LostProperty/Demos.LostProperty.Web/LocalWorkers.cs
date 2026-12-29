using System.Text.Json;
using Demos.Local;
using Demos.LostProperty.Local;
using Featurewise;

namespace Demos.LostProperty.Web;

// The office's workers, in place of the functions that run them on AWS: each link queued in the outbox as
// it arrives, and the charity collection every minute rather than every day, so its effect shows.
public class LocalWorkers(InMemoryStore store, InMemoryOutbox outbox) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var features = new Features(Service.Id)
            .RegisterFeature<HandleItemHandedIn, AnySystemCaller<HandleItemHandedIn.Args>>()
            .RegisterFeature<HandleCharityCollectionDue, AnySystemCaller<HandleCharityCollectionDue.Args>>();
        var json = features.ConfigureJson(new JsonSerializerOptions());
        features
            .RegisterDependencies(services => services.AddSingleton(json))
            .RegisterDependencies(Registrations.Over(store, outbox))
            .Build();

        await Task.WhenAll(InvokeQueued(features, json, stoppingToken), CollectForCharity(features, stoppingToken));
    }

    private async Task InvokeQueued(Features features, JsonSerializerOptions json, CancellationToken stoppingToken)
    {
        while (true)
        {
            await outbox.WaitForMore(stoppingToken);
            foreach (var record in outbox.Take())
            {
                var link = JsonSerializer.Deserialize<Link>(record.Link, json)!;
                await Invoke(features, link, "work-queue", record.Sandbox, record.Id, stoppingToken);
            }
        }
    }

    private async Task CollectForCharity(Features features, CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var sandbox in store.Sandboxes)
                await Invoke(features, new HandleCharityCollectionDue.Args(), "local", sandbox, null, stoppingToken);
        }
    }

    // A failure is logged by Features and isn't tried again, so one bad link doesn't stop the rest.
    private static async Task Invoke(Features features, Link link, string caller, string sandbox, string? key, CancellationToken stoppingToken)
    {
        try
        {
            await features.Invoke(link, SystemCaller.For(caller).In(sandbox), key, stoppingToken);
        }
        catch (Exception) when (!stoppingToken.IsCancellationRequested)
        {
        }
    }
}
