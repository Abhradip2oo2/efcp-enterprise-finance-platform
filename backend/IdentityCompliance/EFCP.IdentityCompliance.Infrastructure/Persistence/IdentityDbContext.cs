using System.Linq.Expressions;
using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Infrastructure.Persistence;

public class IdentityDbContext : DbContext, IUnitOfWork
{
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public IdentityDbContext(
        DbContextOptions<IdentityDbContext> options,
        ITenantContext tenantContext,
        IDateTimeProvider dateTimeProvider)
        : base(options)
    {
        _tenantContext = tenantContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    public Guid? CurrentTenantId => _tenantContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        ApplyTenantQueryFilters(modelBuilder);
    }

    private void ApplyTenantQueryFilters(ModelBuilder modelBuilder)
    {
        // Fail-closed: if CurrentTenantId is null, TenantId == null evaluates to false in SQL.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var tenantProp = Expression.Property(parameter, nameof(ITenantEntity.TenantId));
            var convertToNullable = Expression.Convert(tenantProp, typeof(Guid?));
            var currentTenantExpr = Expression.Property(Expression.Constant(this), nameof(CurrentTenantId));
            var body = Expression.Equal(convertToNullable, currentTenantExpr);
            var lambda = Expression.Lambda(body, parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }

        // Match Role's tenant scope so required Role -> RolePermission navigation stays tenant-isolated without EF warnings.
        modelBuilder.Entity<RolePermission>()
            .HasQueryFilter(rp => rp.Role != null && rp.Role.TenantId == CurrentTenantId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTimeProvider.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog && entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new DomainException("audit.immutable", "Audit logs are append-only and cannot be modified or deleted.");
            }

            if (entry.Entity is BaseEntity baseEntity)
            {
                if (entry.State == EntityState.Added)
                    baseEntity.CreatedAtUtc = utcNow;
                else if (entry.State == EntityState.Modified)
                    baseEntity.UpdatedAtUtc = utcNow;
            }

            if (entry.Entity is ITenantEntity tenantEntity &&
                entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            {
                if (!_tenantContext.HasTenant)
                {
                    throw new DomainException(
                        "tenant.context_missing",
                        $"Cannot persist tenant-scoped entity '{entry.Entity.GetType().Name}' without an active TenantContext.");
                }

                if (tenantEntity.TenantId != _tenantContext.TenantId!.Value)
                {
                    throw new DomainException(
                        "tenant.cross_tenant_write_blocked",
                        $"Cross-tenant write blocked for '{entry.Entity.GetType().Name}'.");
                }
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
