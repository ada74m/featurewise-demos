using System.Text.Json;
using Featurewise;

namespace Demos.Local;

// Enqueues links into the outbox, as part of the invocation's commit, written with the JSON options the
// entrypoint registers, as DynamoDB's outbox holds them.
public class InMemoryWorkQueue(InMemoryOutbox outbox, SandboxedTables tables, InMemoryChanges changes, JsonSerializerOptions json) : IWorkQueue
{
    public void Enqueue(Link<Nil> link)
    {
        var record = new OutboxRecord(Guid.NewGuid().ToString("N"), tables.Sandbox, JsonSerializer.Serialize(link, link.GetType(), json));
        changes.Stage(() => true, () => outbox.Add(record));
    }
}
