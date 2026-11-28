using EFCP.IdentityCompliance.Domain.Common;

namespace EFCP.IdentityCompliance.Domain.Entities;

/// <summary>
/// Global permission catalog shared across tenants (mapped to tenant-scoped Roles).
/// </summary>
public class Permission : BaseEntity
{
    public string Code { get; private set; } = string.Empty;
    public string Module { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; private set; } = new List<RolePermission>();

    private Permission() { }

    public Permission(Guid id, string code, string module, string description)
    {
        Id = id;
        Code = code;
        Module = module;
        Description = description;
    }
}
