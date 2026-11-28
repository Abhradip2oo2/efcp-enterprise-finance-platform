using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Application.Features.Organization;
using EFCP.IdentityCompliance.Domain.Entities;
using EFCP.IdentityCompliance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Infrastructure.Persistence.Repositories;

public sealed class OrganizationRepository : IOrganizationRepository
{
    private readonly IdentityDbContext _db;

    public OrganizationRepository(IdentityDbContext db)
    {
        _db = db;
    }

    public Task<Tenant?> GetCurrentTenantAsync(Guid tenantId, CancellationToken cancellationToken) =>
        _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

    public async Task<int> GetActiveSubscriptionMaxUsersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return await _db.TenantSubscriptions
            .Where(s => s.TenantId == tenantId && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing))
            .OrderByDescending(s => s.CurrentPeriodEndUtc)
            .Select(s => s.Plan!.MaxUsers)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> CountActiveUsersAsync(CancellationToken cancellationToken) =>
        _db.Users.CountAsync(u => u.IsActive, cancellationToken);

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken) =>
        await _db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Name, d.Code, d.ManagerUserId, d.IsActive, d.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    public Task<Department?> GetDepartmentByIdAsync(Guid departmentId, CancellationToken cancellationToken) =>
        _db.Departments.FirstOrDefaultAsync(d => d.Id == departmentId, cancellationToken);

    public Task<bool> DepartmentCodeExistsAsync(string code, CancellationToken cancellationToken) =>
        _db.Departments.AnyAsync(d => d.Code == code, cancellationToken);

    public Task AddDepartmentAsync(Department department, CancellationToken cancellationToken) =>
        _db.Departments.AddAsync(department, cancellationToken).AsTask();

    public async Task<PagedResult<UserDto>> GetUsersPagedAsync(
        string? search,
        Guid? departmentId,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u => u.Email.Contains(term) || u.FullName.ToLower().Contains(term));
        }

        if (departmentId.HasValue)
            query = query.Where(u => u.DepartmentId == departmentId.Value);

        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(u => u.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserDto(
                u.Id,
                u.Email,
                u.FullName,
                u.DepartmentId,
                u.Department != null ? u.Department.Name : null,
                u.IsActive,
                u.LastLoginAtUtc,
                u.UserRoles.Select(ur => ur.Role!.Name).ToArray(),
                false))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserDto>(items, page, pageSize, total);
    }

    public Task<User?> GetUserByIdWithRolesAsync(Guid userId, CancellationToken cancellationToken) =>
        _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public async Task<UserDto?> GetUserDtoByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserDto(
                u.Id,
                u.Email,
                u.FullName,
                u.DepartmentId,
                u.Department != null ? u.Department.Name : null,
                u.IsActive,
                u.LastLoginAtUtc,
                u.UserRoles.Select(ur => ur.Role!.Name).ToArray(),
                false))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> UserExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        _db.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken) =>
        _db.Users.AnyAsync(u => u.Id == userId, cancellationToken);

    public Task AddUserAsync(User user, CancellationToken cancellationToken) =>
        _db.Users.AddAsync(user, cancellationToken).AsTask();

    public async Task<IReadOnlyList<Role>> GetRolesByNamesAsync(IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken)
    {
        var lowerNames = roleNames.Select(r => r.ToLowerInvariant()).ToArray();
        return await _db.Roles
            .Where(r => lowerNames.Contains(r.Name.ToLower()))
            .ToListAsync(cancellationToken);
    }

    public Task ReplaceUserRolesAsync(User user, IReadOnlyCollection<Role> newRoles, CancellationToken cancellationToken)
    {
        var existing = _db.UserRoles.Where(ur => ur.UserId == user.Id).ToList();
        if (existing.Count > 0)
            _db.UserRoles.RemoveRange(existing);

        var replacements = newRoles.Select(r => new UserRole(user.TenantId, user.Id, r.Id));
        return _db.UserRoles.AddRangeAsync(replacements, cancellationToken);
    }

    public async Task RevokeUserRefreshTokensAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var tokens = await _db.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
            token.Revoke(utcNow);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesWithPermissionsAsync(CancellationToken cancellationToken) =>
        await _db.Roles
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoleDto(
                r.Id,
                r.Name,
                r.Description,
                r.IsSystemRole,
                r.RolePermissions.Select(rp => rp.Permission!.Code).ToArray()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken) =>
        await _db.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Select(p => new PermissionDto(p.Id, p.Code, p.Module, p.Description))
            .ToListAsync(cancellationToken);

    public Task AddAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken) =>
        _db.AuditLogs.AddAsync(auditLog, cancellationToken).AsTask();

    public Task AddOutboxMessageAsync(OutboxMessage outboxMessage, CancellationToken cancellationToken) =>
        _db.OutboxMessages.AddAsync(outboxMessage, cancellationToken).AsTask();
}
