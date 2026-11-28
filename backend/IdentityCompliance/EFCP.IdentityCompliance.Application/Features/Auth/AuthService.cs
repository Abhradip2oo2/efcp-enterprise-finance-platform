using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Identity;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Application.Common.Security;
using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Entities;
using EFCP.IdentityCompliance.Domain.Enums;

namespace EFCP.IdentityCompliance.Application.Features.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IAuthRepository _repository;
    private readonly IPasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(
        IAuthRepository repository,
        IPasswordService passwordService,
        IJwtTokenService jwtTokenService,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTime,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthResponseDto> RegisterOrganizationAsync(
        RegisterOrganizationRequest request,
        string? ipAddress,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        if (await _repository.TenantExistsBySlugAsync(normalizedSlug, cancellationToken))
            throw new DomainException("tenant.slug_exists", $"Organization slug '{normalizedSlug}' is already taken.");

        var trialPlan = await _repository.GetPlanByCodeAsync("FREE_TRIAL", cancellationToken)
            ?? throw new InvalidOperationException("Seed subscription plan 'FREE_TRIAL' is missing.");

        var tenant = new Tenant(
            request.OrganizationName,
            normalizedSlug,
            request.GstStateCode,
            request.Currency,
            request.FiscalYearStartMonth);

        await _repository.AddTenantAsync(tenant, cancellationToken);
        _tenantContext.SetTenant(tenant.Id);

        // Provision tenant-scoped roles and map catalog permissions
        var permissions = await _repository.GetAllPermissionsAsync(cancellationToken);
        var permissionByCode = permissions.ToDictionary(p => p.Code, p => p.Id);

        var roles = new List<Role>();
        var rolePermissions = new List<RolePermission>();
        Role? orgAdminRole = null;
        var orgAdminPermissions = new List<string>();

        foreach (var (roleName, permCodes) in RolePermissionDefaults.TenantRoleMap)
        {
            var role = new Role(tenant.Id, roleName, $"Default {roleName} role", isSystemRole: true);
            roles.Add(role);
            if (roleName == SystemRoles.OrganizationAdmin)
                orgAdminRole = role;

            foreach (var code in permCodes)
            {
                if (!permissionByCode.TryGetValue(code, out var permId))
                    continue;
                rolePermissions.Add(new RolePermission(role.Id, permId));
                if (roleName == SystemRoles.OrganizationAdmin)
                    orgAdminPermissions.Add(code);
            }
        }

        await _repository.AddRolesAsync(roles, cancellationToken);
        await _repository.AddRolePermissionsAsync(rolePermissions, cancellationToken);

        var adminUser = new User(tenant.Id, request.AdminEmail, request.AdminFullName, "PENDING");
        adminUser.SetPasswordHash(_passwordService.HashPassword(adminUser, request.Password));
        await _repository.AddUserAsync(adminUser, cancellationToken);

        if (orgAdminRole is not null)
            await _repository.AddUserRoleAsync(new UserRole(tenant.Id, adminUser.Id, orgAdminRole.Id), cancellationToken);

        var utcNow = _dateTime.UtcNow;
        var subscription = new TenantSubscription(
            tenant.Id,
            trialPlan.Id,
            SubscriptionStatus.Trialing,
            utcNow,
            utcNow.AddDays(14),
            utcNow.AddDays(14));
        await _repository.AddTenantSubscriptionAsync(subscription, cancellationToken);

        var assignedRoles = new[] { SystemRoles.OrganizationAdmin };
        var tokenPair = _jwtTokenService.GenerateTokenPair(
            tenant.Id,
            adminUser.Id,
            adminUser.Email,
            adminUser.FullName,
            adminUser.DepartmentId,
            assignedRoles,
            orgAdminPermissions);

        await _repository.AddRefreshTokenAsync(
            new RefreshToken(tenant.Id, adminUser.Id, tokenPair.RefreshTokenHash, tokenPair.RefreshTokenExpiresAtUtc, ipAddress),
            cancellationToken);

        await _repository.AddAuditLogAsync(
            new AuditLog(
                tenant.Id,
                adminUser.Id,
                "IdentityCompliance",
                "OrganizationRegistered",
                nameof(Tenant),
                tenant.Id.ToString(),
                null,
                JsonSerializer.Serialize(new { tenant.Name, tenant.Slug, AdminEmail = adminUser.Email }),
                correlationId,
                utcNow),
            cancellationToken);

        var envelope = new IntegrationEventEnvelope<TenantCreatedV1>(
            Guid.NewGuid(),
            IdentityEventTypes.TenantCreatedV1,
            utcNow,
            tenant.Id,
            adminUser.Id,
            correlationId,
            1,
            new TenantCreatedV1(
                tenant.Id,
                tenant.Name,
                tenant.Slug,
                tenant.GstStateCode,
                tenant.Currency,
                trialPlan.Code,
                trialPlan.MaxMonthlyInvoices,
                trialPlan.AdvancedWorkflowEnabled));

        await _repository.AddOutboxMessageAsync(
            new OutboxMessage(IdentityEventTypes.TenantCreatedV1, JsonSerializer.Serialize(envelope), utcNow),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BuildAuthResponse(tokenPair, tenant.Slug, adminUser, assignedRoles, orgAdminPermissions);
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var normalizedSlug = request.TenantSlug.Trim().ToLowerInvariant();
        var tenant = await _repository.GetTenantBySlugAsync(normalizedSlug, cancellationToken);
        if (tenant is null || tenant.Status != TenantStatus.Active)
            throw new UnauthorizedAccessException("Invalid credentials or inactive organization.");

        _tenantContext.SetTenant(tenant.Id);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var userAuth = await _repository.GetUserAuthByEmailAsync(normalizedEmail, cancellationToken);
        if (userAuth is null || !userAuth.User.IsActive)
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (!_passwordService.VerifyPassword(userAuth.User, request.Password, out var needsRehash))
            throw new UnauthorizedAccessException("Invalid credentials.");

        if (needsRehash)
            userAuth.User.SetPasswordHash(_passwordService.HashPassword(userAuth.User, request.Password));

        var utcNow = _dateTime.UtcNow;
        userAuth.User.RecordLogin(utcNow);

        var tokenPair = _jwtTokenService.GenerateTokenPair(
            tenant.Id,
            userAuth.User.Id,
            userAuth.User.Email,
            userAuth.User.FullName,
            userAuth.User.DepartmentId,
            userAuth.Roles,
            userAuth.Permissions);

        await _repository.AddRefreshTokenAsync(
            new RefreshToken(tenant.Id, userAuth.User.Id, tokenPair.RefreshTokenHash, tokenPair.RefreshTokenExpiresAtUtc, ipAddress),
            cancellationToken);

        await _repository.AddAuditLogAsync(
            new AuditLog(
                tenant.Id,
                userAuth.User.Id,
                "IdentityCompliance",
                "UserLoggedIn",
                nameof(User),
                userAuth.User.Id.ToString(),
                null,
                JsonSerializer.Serialize(new { ipAddress }),
                correlationId,
                utcNow),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BuildAuthResponse(tokenPair, tenant.Slug, userAuth.User, userAuth.Roles, userAuth.Permissions);
    }

    public async Task<AuthResponseDto> RefreshAsync(
        RefreshTokenRequest request,
        string? ipAddress,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var existingToken = await _repository.GetRefreshTokenByHashIgnoreFiltersAsync(tokenHash, cancellationToken);
        if (existingToken is null)
            throw new UnauthorizedAccessException("Invalid refresh token.");

        _tenantContext.SetTenant(existingToken.TenantId);
        var utcNow = _dateTime.UtcNow;

        if (existingToken.RevokedAtUtc is not null)
        {
            // Reuse detection: revoke all active sessions for this user immediately.
            await _repository.RevokeAllActiveUserRefreshTokensAsync(existingToken.UserId, utcNow, cancellationToken);
            await _repository.AddAuditLogAsync(
                new AuditLog(
                    existingToken.TenantId,
                    existingToken.UserId,
                    "IdentityCompliance",
                    "RefreshTokenReuseDetected",
                    nameof(RefreshToken),
                    existingToken.Id.ToString(),
                    null,
                    JsonSerializer.Serialize(new { ipAddress }),
                    correlationId,
                    utcNow),
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            throw new UnauthorizedAccessException("Refresh token reuse detected. Please log in again.");
        }

        if (existingToken.ExpiresAtUtc <= utcNow)
            throw new UnauthorizedAccessException("Refresh token has expired.");

        var tenant = await _repository.GetTenantByIdAsync(existingToken.TenantId, cancellationToken);
        if (tenant is null || tenant.Status != TenantStatus.Active)
            throw new UnauthorizedAccessException("Organization is inactive.");

        var userAuth = await _repository.GetUserAuthByIdAsync(existingToken.UserId, cancellationToken);
        if (userAuth is null || !userAuth.User.IsActive)
            throw new UnauthorizedAccessException("User account is inactive.");

        var newPair = _jwtTokenService.GenerateTokenPair(
            tenant.Id,
            userAuth.User.Id,
            userAuth.User.Email,
            userAuth.User.FullName,
            userAuth.User.DepartmentId,
            userAuth.Roles,
            userAuth.Permissions);

        existingToken.Revoke(utcNow, newPair.RefreshTokenHash);
        await _repository.AddRefreshTokenAsync(
            new RefreshToken(tenant.Id, userAuth.User.Id, newPair.RefreshTokenHash, newPair.RefreshTokenExpiresAtUtc, ipAddress),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BuildAuthResponse(newPair, tenant.Slug, userAuth.User, userAuth.Roles, userAuth.Permissions);
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        string correlationId,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null || _currentUser.TenantId is null)
            throw new UnauthorizedAccessException("Authenticated user context is required.");

        var tokenHash = _jwtTokenService.HashRefreshToken(request.RefreshToken);
        var existingToken = await _repository.GetRefreshTokenByHashIgnoreFiltersAsync(tokenHash, cancellationToken);

        if (existingToken is null ||
            existingToken.UserId != _currentUser.UserId.Value ||
            existingToken.TenantId != _currentUser.TenantId.Value)
        {
            return;
        }

        var utcNow = _dateTime.UtcNow;
        existingToken.Revoke(utcNow);

        await _repository.AddAuditLogAsync(
            new AuditLog(
                _currentUser.TenantId.Value,
                _currentUser.UserId.Value,
                "IdentityCompliance",
                "UserLoggedOut",
                nameof(User),
                _currentUser.UserId.Value.ToString(),
                null,
                null,
                correlationId,
                utcNow),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static AuthResponseDto BuildAuthResponse(
        TokenPairResult pair,
        string tenantSlug,
        User user,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions) =>
        new(
            pair.AccessToken,
            pair.AccessTokenExpiresAtUtc,
            pair.RefreshToken,
            pair.RefreshTokenExpiresAtUtc,
            new AuthenticatedUserDto(
                user.Id,
                user.TenantId,
                tenantSlug,
                user.Email,
                user.FullName,
                user.DepartmentId,
                roles,
                permissions));
}
