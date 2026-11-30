using Amazon.Lambda.Core;
using Amazon.Lambda.DynamoDBEvents;
using Featurewise;
using Microsoft.Extensions.DependencyInjection;

namespace Demos.LostProperty.Functions;

// The office's queue worker: the workers its features put work off for.
public class QueueWorker
{
    private readonly Demos.Functions.QueueWorker _worker;

    public QueueWorker() : this(Aws.Registrations.Register)
    {
    }

    public QueueWorker(Action<IServiceCollection> registerDependencies)
    {
        _worker = new Demos.Functions.QueueWorker(Service.Id, features => features
            .RegisterFeature<HandleItemHandedIn, AnySystemCaller<HandleItemHandedIn.Args>>(),
            registerDependencies);
    }

    public Task<StreamsEventResponse> Handle(DynamoDBEvent streamEvent, ILambdaContext context) =>
        _worker.Handle(streamEvent, context);
}
