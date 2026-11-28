using EFCP.IdentityCompliance.Application.Features.Auth;
using EFCP.IdentityCompliance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Infrastructure.Persistence.Repositories;

public sealed class AuthRepository : IAuthRepository
{
    private readonly IdentityDbContext _db;

    public AuthRepository(IdentityDbContext db)
    {
        _db = db;
    }

    public Task<bool> TenantExistsBySlugAsync(string normalizedSlug, CancellationToken cancellationToken) =>
        _db.Tenants.AnyAsync(t => t.Slug == normalizedSlug, cancellationToken);

    public Task<Tenant?> GetTenantBySlugAsync(string normalizedSlug, CancellationToken cancellationToken) =>
        _db.Tenants.FirstOrDefaultAsync(t => t.Slug == normalizedSlug, cancellationToken);

    public Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken cancellationToken) =>
        _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

    public Task<SubscriptionPlan?> GetPlanByCodeAsync(string code, CancellationToken cancellationToken) =>
        _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Code == code && p.IsActive, cancellationToken);

    public async Task<IReadOnlyList<Permission>> GetAllPermissionsAsync(CancellationToken cancellationToken) =>
        await _db.Permissions.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<UserAuthProjection?> GetUserAuthByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role!)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission!)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        return MapProjection(user);
    }

    public async Task<UserAuthProjection?> GetUserAuthByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role!)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission!)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        return MapProjection(user);
    }

    public Task<RefreshToken?> GetRefreshTokenByHashIgnoreFiltersAsync(string tokenHash, CancellationToken cancellationToken) =>
        _db.RefreshTokens.IgnoreQueryFilters().FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

    public async Task RevokeAllActiveUserRefreshTokensAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var activeTokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
            token.Revoke(utcNow);
    }

    public Task AddTenantAsync(Tenant tenant, CancellationToken cancellationToken) =>
        _db.Tenants.AddAsync(tenant, cancellationToken).AsTask();

    public Task AddRolesAsync(IEnumerable<Role> roles, CancellationToken cancellationToken) =>
        _db.Roles.AddRangeAsync(roles, cancellationToken);

    public Task AddRolePermissionsAsync(IEnumerable<RolePermission> rolePermissions, CancellationToken cancellationToken) =>
        _db.RolePermissions.AddRangeAsync(rolePermissions, cancellationToken);

    public Task AddUserAsync(User user, CancellationToken cancellationToken) =>
        _db.Users.AddAsync(user, cancellationToken).AsTask();

    public Task AddUserRoleAsync(UserRole userRole, CancellationToken cancellationToken) =>
        _db.UserRoles.AddAsync(userRole, cancellationToken).AsTask();

    public Task AddTenantSubscriptionAsync(TenantSubscription subscription, CancellationToken cancellationToken) =>
        _db.TenantSubscriptions.AddAsync(subscription, cancellationToken).AsTask();

    public Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken) =>
        _db.RefreshTokens.AddAsync(refreshToken, cancellationToken).AsTask();

    public Task AddAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken) =>
        _db.AuditLogs.AddAsync(auditLog, cancellationToken).AsTask();

    public Task AddOutboxMessageAsync(OutboxMessage outboxMessage, CancellationToken cancellationToken) =>
        _db.OutboxMessages.AddAsync(outboxMessage, cancellationToken).AsTask();

    private static UserAuthProjection? MapProjection(User? user)
    {
        if (user is null)
            return null;

        var roles = user.UserRoles
            .Where(ur => ur.Role is not null)
            .Select(ur => ur.Role!.Name)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var permissions = user.UserRoles
            .Where(ur => ur.Role is not null)
            .SelectMany(ur => ur.Role!.RolePermissions)
            .Where(rp => rp.Permission is not null)
            .Select(rp => rp.Permission!.Code)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new UserAuthProjection(user, roles, permissions);
    }
}
