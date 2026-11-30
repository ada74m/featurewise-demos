using Amazon.Lambda.DynamoDBEvents;

namespace Demos.Local;

// A link as the outbox keeps it: the sandbox it was enqueued in, and its JSON, which names its feature and
// carries the invocation that made it as its CausedBy, so that the worker's invocation is linked to its cause.
public record OutboxRecord(string Id, string Sandbox, string Link)
{
    // The record as DynamoDB's stream would deliver it to the queue worker, once it's inserted.
    public DynamoDBEvent.DynamodbStreamRecord ToStreamRecord() =>
        new()
        {
            EventID = Id,
            EventName = "INSERT",
            Dynamodb = new DynamoDBEvent.StreamRecord
            {
                SequenceNumber = Id,
                NewImage = new Dictionary<string, DynamoDBEvent.AttributeValue>
                {
                    ["Sandbox"] = new() { S = Sandbox },
                    ["Link"] = new() { S = Link }
                }
            }
        };

    public static DynamoDBEvent ToStreamEvent(IEnumerable<OutboxRecord> records) =>
        new() { Records = records.Select(record => record.ToStreamRecord()).ToList() };
}
