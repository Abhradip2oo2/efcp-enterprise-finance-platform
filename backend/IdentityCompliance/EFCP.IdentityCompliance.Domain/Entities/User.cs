using EFCP.IdentityCompliance.Domain.Common;

namespace EFCP.IdentityCompliance.Domain.Entities;

public class User : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public DateTime? LastLoginAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public Tenant? Tenant { get; private set; }
    public Department? Department { get; private set; }
    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    private User() { }

    public User(Guid tenantId, string email, string fullName, string passwordHash, Guid? departmentId = null)
    {
        if (tenantId == Guid.Empty)
            throw new DomainException("user.invalid_tenant", "TenantId is required.");
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("user.invalid_email", "Email is required.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("user.invalid_name", "Full name is required.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("user.invalid_password", "Password hash is required.");

        TenantId = tenantId;
        Email = email.Trim().ToLowerInvariant();
        FullName = fullName.Trim();
        PasswordHash = passwordHash;
        DepartmentId = departmentId;
        IsActive = true;
    }

    public void UpdateProfile(string fullName, Guid? departmentId)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("user.invalid_name", "Full name is required.");
        FullName = fullName.Trim();
        DepartmentId = departmentId;
    }

    public void SetPasswordHash(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new DomainException("user.invalid_password", "Password hash cannot be empty.");
        PasswordHash = newPasswordHash;
    }

    public void RecordLogin(DateTime utcNow) => LastLoginAtUtc = utcNow;
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
