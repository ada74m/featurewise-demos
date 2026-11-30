using System.Text.Json;
using Amazon.DynamoDBv2.Model;
using Featurewise;

namespace Demos.Aws;

// Enqueues links into the outbox, rows in the demos' table under outbox#<id>, as part of the invocation's
// commit. DynamoDB's stream delivers each to the queue worker, with the sandbox it was enqueued in, and TTL
// removes it a day later. Each link is written with the JSON options the entrypoint registers, which name
// its feature, and it carries the invocation that made it as its CausedBy.
public class DynamoWorkQueue(DynamoChanges changes, DynamoTables tables, TimeProvider clock, DynamoSettings settings, JsonSerializerOptions json) : IWorkQueue
{
    public void Enqueue(Link<Nil> link)
    {
        var row = new Dictionary<string, AttributeValue>
        {
            ["Sandbox"] = new() { S = tables.Sandbox },
            ["Key"] = new() { S = $"outbox#{Guid.NewGuid():N}" },
            ["Link"] = new() { S = JsonSerializer.Serialize(link, link.GetType(), json) },
            ["Expires"] = new() { N = (clock.GetUtcNow() + settings.OutboxLifetime).ToUnixTimeSeconds().ToString() }
        };

        changes.Stage(() => new TransactWriteItem { Put = new Put { TableName = settings.TableName, Item = row } });
    }
}
