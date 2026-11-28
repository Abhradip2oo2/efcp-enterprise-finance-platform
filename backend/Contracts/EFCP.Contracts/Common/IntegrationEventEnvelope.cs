namespace EFCP.Contracts.Common;

/// <summary>
/// Versioned envelope wrapping every asynchronous integration event published via RabbitMQ.
/// </summary>
public sealed record IntegrationEventEnvelope<TData>(
    Guid EventId,
    string EventType,
    DateTime OccurredAtUtc,
    Guid TenantId,
    Guid? ActorUserId,
    string CorrelationId,
    int Version,
    TData Data);
