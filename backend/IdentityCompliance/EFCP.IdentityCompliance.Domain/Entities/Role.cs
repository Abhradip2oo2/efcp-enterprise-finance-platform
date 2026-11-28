using EFCP.IdentityCompliance.Domain.Common;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class Role : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsSystemRole { get; private set; }

    public Tenant? Tenant { get; private set; }
    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();
    public ICollection<RolePermission> RolePermissions { get; private set; } = new List<RolePermission>();

    private Role() { }

    public Role(Guid tenantId, string name, string description, bool isSystemRole = false)
    {
        if (tenantId == Guid.Empty)
            throw new DomainException("role.invalid_tenant", "TenantId is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("role.invalid_name", "Role name is required.");

        TenantId = tenantId;
        Name = name.Trim();
        Description = description.Trim();
        IsSystemRole = isSystemRole;
    }
}
