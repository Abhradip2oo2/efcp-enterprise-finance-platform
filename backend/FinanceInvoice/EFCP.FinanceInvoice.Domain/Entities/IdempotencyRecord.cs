using EFCP.FinanceInvoice.Domain.Common;

namespace EFCP.FinanceInvoice.Domain.Entities;

public class IdempotencyRecord : ITenantEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TenantId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string Endpoint { get; private set; } = string.Empty;
    public int ResponseStatusCode { get; private set; }
    public string ResponseBodyJson { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    private IdempotencyRecord() { }

    public IdempotencyRecord(
        Guid tenantId,
        string idempotencyKey,
        string endpoint,
        int responseStatusCode,
        string responseBodyJson,
        DateTime createdAtUtc)
    {
        TenantId = tenantId;
        IdempotencyKey = idempotencyKey.Trim();
        Endpoint = endpoint.Trim();
        ResponseStatusCode = responseStatusCode;
        ResponseBodyJson = responseBodyJson;
        CreatedAtUtc = createdAtUtc;
    }
}
