using EFCP.FinanceInvoice.Domain.Common;

namespace EFCP.FinanceInvoice.Domain.Entities;

/// <summary>
/// Read-only projection of Identity Service departments, updated asynchronously via DepartmentUpdatedV1 events.
/// </summary>
public class DepartmentSnapshot : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public Guid? ManagerUserId { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private DepartmentSnapshot() { }

    public DepartmentSnapshot(Guid id, Guid tenantId, string name, string code, Guid? managerUserId, bool isActive, DateTime updatedAtUtc)
    {
        Id = id;
        TenantId = tenantId;
        Name = name;
        Code = code;
        ManagerUserId = managerUserId;
        IsActive = isActive;
        UpdatedAtUtc = updatedAtUtc;
    }

    public void Update(string name, string code, Guid? managerUserId, bool isActive, DateTime updatedAtUtc)
    {
        Name = name;
        Code = code;
        ManagerUserId = managerUserId;
        IsActive = isActive;
        UpdatedAtUtc = updatedAtUtc;
    }
}
