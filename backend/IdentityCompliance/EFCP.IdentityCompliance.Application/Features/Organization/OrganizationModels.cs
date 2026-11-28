using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Domain.Entities;

namespace EFCP.IdentityCompliance.Application.Features.Organization;

public sealed record TenantSettingsDto(
    Guid Id,
    string Name,
    string Slug,
    string GstStateCode,
    string Currency,
    int FiscalYearStartMonth,
    string Status);

public sealed record UpdateTenantSettingsRequest(
    string Name,
    string GstStateCode,
    string Currency,
    int FiscalYearStartMonth);

public sealed record DepartmentDto(
    Guid Id,
    string Name,
    string Code,
    Guid? ManagerUserId,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record CreateDepartmentRequest(string Name, string Code, Guid? ManagerUserId);

public sealed record UpdateDepartmentRequest(string Name, Guid? ManagerUserId, bool IsActive);

public sealed record UserDto(
    Guid Id,
    string Email,
    string FullName,
    Guid? DepartmentId,
    string? DepartmentName,
    bool IsActive,
    DateTime? LastLoginAtUtc,
    IReadOnlyCollection<string> Roles,
    bool InvitationEmailSent = false);

public sealed record CreateUserRequest(
    string Email,
    string FullName,
    string Password,
    Guid? DepartmentId,
    IReadOnlyCollection<string> Roles);

public sealed record UpdateUserRequest(string FullName, Guid? DepartmentId);

public sealed record ChangeUserStatusRequest(bool IsActive);

public sealed record AssignUserRolesRequest(IReadOnlyCollection<string> Roles);

public sealed record RoleDto(
    Guid Id,
    string Name,
    string Description,
    bool IsSystemRole,
    IReadOnlyCollection<string> Permissions);

public sealed record PermissionDto(Guid Id, string Code, string Module, string Description);

public interface IOrganizationRepository
{
    Task<Tenant?> GetCurrentTenantAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<int> GetActiveSubscriptionMaxUsersAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<int> CountActiveUsersAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken);
    Task<Department?> GetDepartmentByIdAsync(Guid departmentId, CancellationToken cancellationToken);
    Task<bool> DepartmentCodeExistsAsync(string code, CancellationToken cancellationToken);
    Task AddDepartmentAsync(Department department, CancellationToken cancellationToken);

    Task<PagedResult<UserDto>> GetUsersPagedAsync(string? search, Guid? departmentId, bool? isActive, int page, int pageSize, CancellationToken cancellationToken);
    Task<User?> GetUserByIdWithRolesAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserDto?> GetUserDtoByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> UserExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken);
    Task AddUserAsync(User user, CancellationToken cancellationToken);
    Task<IReadOnlyList<Role>> GetRolesByNamesAsync(IReadOnlyCollection<string> roleNames, CancellationToken cancellationToken);
    Task ReplaceUserRolesAsync(User user, IReadOnlyCollection<Role> newRoles, CancellationToken cancellationToken);
    Task RevokeUserRefreshTokensAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleDto>> GetRolesWithPermissionsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken);

    Task AddAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken);
    Task AddOutboxMessageAsync(OutboxMessage outboxMessage, CancellationToken cancellationToken);
}
