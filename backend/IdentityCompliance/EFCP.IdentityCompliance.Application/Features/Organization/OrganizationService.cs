using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Identity;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Application.Common.Models;
using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Entities;

namespace EFCP.IdentityCompliance.Application.Features.Organization;

public interface IOrganizationService
{
    Task<TenantSettingsDto> GetCurrentTenantAsync(CancellationToken cancellationToken);
    Task<TenantSettingsDto> UpdateTenantSettingsAsync(UpdateTenantSettingsRequest request, string correlationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken);
    Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequest request, string correlationId, CancellationToken cancellationToken);
    Task<DepartmentDto> UpdateDepartmentAsync(Guid departmentId, UpdateDepartmentRequest request, string correlationId, CancellationToken cancellationToken);

    Task<PagedResult<UserDto>> GetUsersAsync(string? search, Guid? departmentId, bool? isActive, int page, int pageSize, CancellationToken cancellationToken);
    Task<UserDto> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserDto> CreateUserAsync(CreateUserRequest request, string correlationId, CancellationToken cancellationToken);
    Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, string correlationId, CancellationToken cancellationToken);
    Task ChangeUserStatusAsync(Guid userId, bool isActive, string correlationId, CancellationToken cancellationToken);
    Task<UserDto> AssignUserRolesAsync(Guid userId, AssignUserRolesRequest request, string correlationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken);
}

public sealed class OrganizationService : IOrganizationService
{
    private readonly IOrganizationRepository _repository;
    private readonly IPasswordService _passwordService;
    private readonly IEmailSender _emailSender;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    public OrganizationService(
        IOrganizationRepository repository,
        IPasswordService passwordService,
        IEmailSender emailSender,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _passwordService = passwordService;
        _emailSender = emailSender;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    public async Task<TenantSettingsDto> GetCurrentTenantAsync(CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var tenant = await _repository.GetCurrentTenantAsync(tenantId, cancellationToken)
            ?? throw new KeyNotFoundException("Tenant not found.");
        return MapTenant(tenant);
    }

    public async Task<TenantSettingsDto> UpdateTenantSettingsAsync(
        UpdateTenantSettingsRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var tenant = await _repository.GetCurrentTenantAsync(tenantId, cancellationToken)
            ?? throw new KeyNotFoundException("Tenant not found.");

        var before = new { tenant.Name, tenant.GstStateCode, tenant.Currency, tenant.FiscalYearStartMonth };
        tenant.UpdateSettings(request.Name, request.GstStateCode, request.Currency, request.FiscalYearStartMonth);
        var after = new { tenant.Name, tenant.GstStateCode, tenant.Currency, tenant.FiscalYearStartMonth };

        await AddAuditAsync(tenantId, "TenantSettingsUpdated", nameof(Tenant), tenant.Id.ToString(), before, after, correlationId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapTenant(tenant);
    }

    public Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken) =>
        _repository.GetDepartmentsAsync(cancellationToken);

    public async Task<DepartmentDto> CreateDepartmentAsync(
        CreateDepartmentRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await _repository.DepartmentCodeExistsAsync(normalizedCode, cancellationToken))
            throw new DomainException("department.code_exists", $"Department code '{normalizedCode}' already exists.");

        await EnsureManagerBelongsToTenantAsync(request.ManagerUserId, cancellationToken);

        var dept = new Department(tenantId, request.Name, normalizedCode, request.ManagerUserId);
        await _repository.AddDepartmentAsync(dept, cancellationToken);

        await AddAuditAsync(tenantId, "DepartmentCreated", nameof(Department), dept.Id.ToString(), null,
            new { dept.Name, dept.Code, dept.ManagerUserId }, correlationId, cancellationToken);

        await EnqueueEventAsync(
            tenantId,
            IdentityEventTypes.DepartmentUpdatedV1,
            new DepartmentUpdatedV1(dept.Id, tenantId, dept.Name, dept.Code, dept.ManagerUserId, dept.IsActive),
            correlationId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new DepartmentDto(dept.Id, dept.Name, dept.Code, dept.ManagerUserId, dept.IsActive, dept.CreatedAtUtc);
    }

    public async Task<DepartmentDto> UpdateDepartmentAsync(
        Guid departmentId,
        UpdateDepartmentRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var dept = await _repository.GetDepartmentByIdAsync(departmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Department not found.");

        await EnsureManagerBelongsToTenantAsync(request.ManagerUserId, cancellationToken);

        var before = new { dept.Name, dept.ManagerUserId, dept.IsActive };
        dept.Update(request.Name, request.ManagerUserId, request.IsActive);
        var after = new { dept.Name, dept.ManagerUserId, dept.IsActive };

        await AddAuditAsync(tenantId, "DepartmentUpdated", nameof(Department), dept.Id.ToString(), before, after, correlationId, cancellationToken);

        await EnqueueEventAsync(
            tenantId,
            IdentityEventTypes.DepartmentUpdatedV1,
            new DepartmentUpdatedV1(dept.Id, tenantId, dept.Name, dept.Code, dept.ManagerUserId, dept.IsActive),
            correlationId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new DepartmentDto(dept.Id, dept.Name, dept.Code, dept.ManagerUserId, dept.IsActive, dept.CreatedAtUtc);
    }

    public Task<PagedResult<UserDto>> GetUsersAsync(
        string? search,
        Guid? departmentId,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return _repository.GetUsersPagedAsync(search, departmentId, isActive, page, pageSize, cancellationToken);
    }

    public async Task<UserDto> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        await _repository.GetUserDtoByIdAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

    public async Task<UserDto> CreateUserAsync(
        CreateUserRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _repository.UserExistsByEmailAsync(normalizedEmail, cancellationToken))
            throw new DomainException("user.email_exists", $"User '{normalizedEmail}' already exists in this organization.");

        var maxUsers = await _repository.GetActiveSubscriptionMaxUsersAsync(tenantId, cancellationToken);
        var activeUsers = await _repository.CountActiveUsersAsync(cancellationToken);
        if (maxUsers > 0 && activeUsers >= maxUsers)
            throw new DomainException("subscription.user_limit_reached", $"Active user limit ({maxUsers}) reached for your current plan.");

        await EnsureDepartmentBelongsToTenantAsync(request.DepartmentId, cancellationToken);
        var roles = await ResolveValidRolesAsync(request.Roles, cancellationToken);

        var user = new User(tenantId, normalizedEmail, request.FullName, "PENDING", request.DepartmentId);
        user.SetPasswordHash(_passwordService.HashPassword(user, request.Password));

        await _repository.AddUserAsync(user, cancellationToken);
        await _repository.ReplaceUserRolesAsync(user, roles, cancellationToken);

        var roleNames = roles.Select(r => r.Name).ToArray();
        await AddAuditAsync(tenantId, "UserCreated", nameof(User), user.Id.ToString(), null,
            new { user.Email, user.FullName, user.DepartmentId, Roles = roleNames }, correlationId, cancellationToken);

        await EnqueueEventAsync(
            tenantId,
            IdentityEventTypes.UserCreatedV1,
            new UserCreatedV1(user.Id, tenantId, user.Email, user.FullName, user.DepartmentId, roleNames),
            correlationId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var emailSent = false;
        var tenant = await _repository.GetCurrentTenantAsync(tenantId, cancellationToken);
        if (tenant is not null)
        {
            try
            {
                await _emailSender.SendUserInvitationAsync(user.Email, user.FullName, tenant.Name, tenant.Slug, roleNames, cancellationToken);
                emailSent = true;
            }
            catch
            {
                // Email delivery failures do not roll back user provisioning
                emailSent = false;
            }
        }

        var dto = await _repository.GetUserDtoByIdAsync(user.Id, cancellationToken)
            ?? throw new InvalidOperationException("Created user could not be loaded.");
        return dto with { InvitationEmailSent = emailSent };
    }

    public async Task<UserDto> UpdateUserAsync(
        Guid userId,
        UpdateUserRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var user = await _repository.GetUserByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        await EnsureDepartmentBelongsToTenantAsync(request.DepartmentId, cancellationToken);

        var before = new { user.FullName, user.DepartmentId };
        user.UpdateProfile(request.FullName, request.DepartmentId);
        var after = new { user.FullName, user.DepartmentId };

        await AddAuditAsync(tenantId, "UserUpdated", nameof(User), user.Id.ToString(), before, after, correlationId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await _repository.GetUserDtoByIdAsync(user.Id, cancellationToken)
            ?? throw new InvalidOperationException("Updated user could not be loaded.");
    }

    public async Task ChangeUserStatusAsync(
        Guid userId,
        bool isActive,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        if (!isActive && _currentUser.UserId == userId)
            throw new DomainException("user.cannot_deactivate_self", "You cannot deactivate your own active account.");

        var user = await _repository.GetUserByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        var before = new { user.IsActive };
        if (isActive)
        {
            user.Activate();
        }
        else
        {
            user.Deactivate();
            await _repository.RevokeUserRefreshTokensAsync(user.Id, _dateTime.UtcNow, cancellationToken);
        }

        await AddAuditAsync(tenantId, isActive ? "UserActivated" : "UserDeactivated", nameof(User), user.Id.ToString(),
            before, new { user.IsActive }, correlationId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserDto> AssignUserRolesAsync(
        Guid userId,
        AssignUserRolesRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tenantId = RequireTenantId();
        var user = await _repository.GetUserByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("User not found.");

        var roles = await ResolveValidRolesAsync(request.Roles, cancellationToken);
        var beforeRoles = user.UserRoles.Select(ur => ur.Role?.Name).Where(n => n is not null).ToArray();
        await _repository.ReplaceUserRolesAsync(user, roles, cancellationToken);
        var afterRoles = roles.Select(r => r.Name).ToArray();

        await AddAuditAsync(tenantId, "UserRolesAssigned", nameof(User), user.Id.ToString(),
            new { Roles = beforeRoles }, new { Roles = afterRoles }, correlationId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await _repository.GetUserDtoByIdAsync(user.Id, cancellationToken)
            ?? throw new InvalidOperationException("Updated user could not be loaded.");
    }

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken) =>
        _repository.GetRolesWithPermissionsAsync(cancellationToken);

    public Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken) =>
        _repository.GetPermissionsAsync(cancellationToken);

    private Guid RequireTenantId() =>
        _tenantContext.TenantId ?? throw new UnauthorizedAccessException("Tenant context is missing.");

    private async Task EnsureDepartmentBelongsToTenantAsync(Guid? departmentId, CancellationToken cancellationToken)
    {
        if (!departmentId.HasValue)
            return;

        if (await _repository.GetDepartmentByIdAsync(departmentId.Value, cancellationToken) is null)
            throw new DomainException("department.not_found", "Selected department does not exist in this organization.");
    }

    private async Task EnsureManagerBelongsToTenantAsync(Guid? managerUserId, CancellationToken cancellationToken)
    {
        if (!managerUserId.HasValue)
            return;

        if (!await _repository.UserExistsAsync(managerUserId.Value, cancellationToken))
            throw new DomainException("department.invalid_manager", "Selected manager does not belong to this organization.");
    }

    private async Task<IReadOnlyList<Role>> ResolveValidRolesAsync(
        IReadOnlyCollection<string> roleNames,
        CancellationToken cancellationToken)
    {
        var distinct = roleNames.Select(r => r.Trim()).Where(r => !string.IsNullOrEmpty(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var roles = await _repository.GetRolesByNamesAsync(distinct, cancellationToken);
        if (roles.Count != distinct.Length)
            throw new DomainException("role.not_found", "One or more specified roles do not exist in this organization.");

        return roles;
    }

    private Task AddAuditAsync(
        Guid tenantId,
        string action,
        string entityType,
        string entityId,
        object? before,
        object? after,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var entry = new AuditLog(
            tenantId,
            _currentUser.UserId,
            "IdentityCompliance",
            action,
            entityType,
            entityId,
            before is null ? null : JsonSerializer.Serialize(before),
            after is null ? null : JsonSerializer.Serialize(after),
            correlationId,
            _dateTime.UtcNow);

        return _repository.AddAuditLogAsync(entry, cancellationToken);
    }

    private Task EnqueueEventAsync<T>(
        Guid tenantId,
        string eventType,
        T payload,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var utcNow = _dateTime.UtcNow;
        var envelope = new IntegrationEventEnvelope<T>(
            Guid.NewGuid(),
            eventType,
            utcNow,
            tenantId,
            _currentUser.UserId,
            correlationId,
            1,
            payload);

        return _repository.AddOutboxMessageAsync(
            new OutboxMessage(eventType, JsonSerializer.Serialize(envelope), utcNow),
            cancellationToken);
    }

    private static TenantSettingsDto MapTenant(Tenant t) =>
        new(t.Id, t.Name, t.Slug, t.GstStateCode, t.Currency, t.FiscalYearStartMonth, t.Status.ToString());
}
