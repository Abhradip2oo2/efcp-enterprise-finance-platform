using EFCP.IdentityCompliance.Domain.Common;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class Department : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public Guid? ManagerUserId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Tenant? Tenant { get; private set; }
    public ICollection<User> Users { get; private set; } = new List<User>();

    private Department() { }

    public Department(Guid tenantId, string name, string code, Guid? managerUserId = null)
    {
        if (tenantId == Guid.Empty)
            throw new DomainException("department.invalid_tenant", "TenantId is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("department.invalid_name", "Department name is required.");
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("department.invalid_code", "Department code is required.");

        TenantId = tenantId;
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        ManagerUserId = managerUserId;
        IsActive = true;
    }

    public void Update(string name, Guid? managerUserId, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("department.invalid_name", "Department name is required.");
        Name = name.Trim();
        ManagerUserId = managerUserId;
        IsActive = isActive;
    }
}
