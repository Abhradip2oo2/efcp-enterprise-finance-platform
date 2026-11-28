namespace EFCP.IdentityCompliance.Domain.Entities;

public class OutboxMessage
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string EventType { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }

    private OutboxMessage() { }

    public OutboxMessage(string eventType, string payloadJson, DateTime occurredAtUtc)
    {
        EventType = eventType;
        PayloadJson = payloadJson;
        OccurredAtUtc = occurredAtUtc;
    }

    public void MarkProcessed(DateTime utcNow) => ProcessedAtUtc = utcNow;

    public void RecordFailure(string error)
    {
        RetryCount++;
        LastError = error.Length > 2000 ? error[..2000] : error;
    }
}
