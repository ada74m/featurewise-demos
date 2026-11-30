using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.Lambda.DynamoDBEvents;
using Featurewise;
using Microsoft.Extensions.DependencyInjection;

namespace Demos.Functions;

// Invokes the links a demo's features put off for its workers. DynamoDB's stream delivers each link
// committed to the outbox; this reads it and invokes it, as a caller working in the sandbox it was enqueued
// in. The link carries the invocation that made it as its cause, so a story's trace runs on through the
// outbox. Delivery is at least once, so the workers are idempotent. Each demo's QueueWorker function holds
// one, given the demo's workers and facilities.
public class QueueWorker
{
    private readonly Features _features;
    private readonly JsonSerializerOptions _json;

    public QueueWorker(string service, Func<Features, Features> registerFeatures, Action<IServiceCollection> registerDependencies)
    {
        _features = registerFeatures(new Features(service));
        _json = _features.ConfigureJson(new JsonSerializerOptions());
        _features
            .RegisterDependencies(services => services.AddSingleton(_json))
            .RegisterDependencies(registerDependencies)
            .Build();
    }

    // A stream's records must be handled in order, so the first that fails, and everything after it, is
    // reported back for the stream to deliver again. The event source mapping must have
    // ReportBatchItemFailures turned on.
    public async Task<StreamsEventResponse> Handle(DynamoDBEvent streamEvent, ILambdaContext context)
    {
        using var timeout = new CancellationTokenSource(context.RemainingTime - TimeSpan.FromSeconds(1));
        foreach (var record in streamEvent.Records ?? [])
        {
            if (record.EventName != "INSERT")
                continue;

            try
            {
                var image = record.Dynamodb.NewImage;
                var link = JsonSerializer.Deserialize<Link>(image["Link"].S, _json)
                    ?? throw new JsonException("the outbox's link is null");
                var caller = SystemCaller.For("work-queue").In(image["Sandbox"].S);
                await _features.Invoke(link, caller, record.EventID, timeout.Token);
            }
            catch (Exception e)
            {
                // Features logs failures inside an invocation; this also covers links that never got that
                // far, such as unreadable ones.
                context.Logger.LogError($"Link {record.EventID} failed: {e.Message}");
                return new StreamsEventResponse
                {
                    BatchItemFailures = [new StreamsEventResponse.BatchItemFailure { ItemIdentifier = record.Dynamodb.SequenceNumber }]
                };
            }
        }

        return new StreamsEventResponse { BatchItemFailures = [] };
    }
}
