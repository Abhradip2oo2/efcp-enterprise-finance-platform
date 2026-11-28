using EFCP.IdentityCompliance.Domain.Entities;

namespace EFCP.IdentityCompliance.Application.Features.Auth;

public sealed record UserAuthProjection(
    User User,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);

public interface IAuthRepository
{
    Task<bool> TenantExistsBySlugAsync(string normalizedSlug, CancellationToken cancellationToken);
    Task<Tenant?> GetTenantBySlugAsync(string normalizedSlug, CancellationToken cancellationToken);
    Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<SubscriptionPlan?> GetPlanByCodeAsync(string code, CancellationToken cancellationToken);
    Task<IReadOnlyList<Permission>> GetAllPermissionsAsync(CancellationToken cancellationToken);
    Task<UserAuthProjection?> GetUserAuthByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<UserAuthProjection?> GetUserAuthByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<RefreshToken?> GetRefreshTokenByHashIgnoreFiltersAsync(string tokenHash, CancellationToken cancellationToken);
    Task RevokeAllActiveUserRefreshTokensAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken);

    Task AddTenantAsync(Tenant tenant, CancellationToken cancellationToken);
    Task AddRolesAsync(IEnumerable<Role> roles, CancellationToken cancellationToken);
    Task AddRolePermissionsAsync(IEnumerable<RolePermission> rolePermissions, CancellationToken cancellationToken);
    Task AddUserAsync(User user, CancellationToken cancellationToken);
    Task AddUserRoleAsync(UserRole userRole, CancellationToken cancellationToken);
    Task AddTenantSubscriptionAsync(TenantSubscription subscription, CancellationToken cancellationToken);
    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken);
    Task AddAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken);
    Task AddOutboxMessageAsync(OutboxMessage outboxMessage, CancellationToken cancellationToken);
}
