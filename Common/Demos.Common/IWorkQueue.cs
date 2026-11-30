using Featurewise;

namespace Demos;

// Puts work off for the service's own workers: a feature enqueues a link to a worker, and the worker is
// invoked with it later. Enqueueing stages the link in the invocation's IChanges, in the outbox, so it goes
// out if, and only if, the feature's other writes are committed with it.
public interface IWorkQueue
{
    void Enqueue(Link<Nil> link);
}
