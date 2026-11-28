namespace EFCP.IdentityCompliance.Domain.Entities;

public class ProcessedEvent
{
    public Guid EventId { get; private set; }
    public string ConsumerName { get; private set; } = string.Empty;
    public DateTime ProcessedAtUtc { get; private set; }

    private ProcessedEvent() { }

    public ProcessedEvent(Guid eventId, string consumerName, DateTime processedAtUtc)
    {
        EventId = eventId;
        ConsumerName = consumerName;
        ProcessedAtUtc = processedAtUtc;
    }
}
