using Demos.Local;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Demos.Testing;

// Facilities for tests that must hold of every implementation, in memory and on DynamoDB alike.
public interface ITestFacilities
{
    FakeTimeProvider Clock { get; }

    void Register(IServiceCollection services);

    // The links committed to the work queue so far, taken out of the outbox.
    Task<IReadOnlyList<OutboxRecord>> TakeQueued();

    Task<IReadOnlyList<string>> Sandboxes();
}
