using System.Linq.Expressions;
using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence;

public class FinanceDbContext : DbContext, IUnitOfWork
{
    private readonly ITenantContext _tenantContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public FinanceDbContext(
        DbContextOptions<FinanceDbContext> options,
        ITenantContext tenantContext,
        IDateTimeProvider dateTimeProvider)
        : base(options)
    {
        _tenantContext = tenantContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<VendorDocument> VendorDocuments => Set<VendorDocument>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<InvoiceTax> InvoiceTaxes => Set<InvoiceTax>();
    public DbSet<ApprovalWorkflow> ApprovalWorkflows => Set<ApprovalWorkflow>();
    public DbSet<ApprovalRule> ApprovalRules => Set<ApprovalRule>();
    public DbSet<ApprovalStep> ApprovalSteps => Set<ApprovalStep>();
    public DbSet<ApprovalAction> ApprovalActions => Set<ApprovalAction>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
    public DbSet<TenantEntitlementSnapshot> TenantEntitlementSnapshots => Set<TenantEntitlementSnapshot>();
    public DbSet<DepartmentSnapshot> DepartmentSnapshots => Set<DepartmentSnapshot>();

    public Guid? CurrentTenantId => _tenantContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinanceDbContext).Assembly);
        ApplyTenantQueryFilters(modelBuilder);
    }

    private void ApplyTenantQueryFilters(ModelBuilder modelBuilder)
    {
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
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = _dateTimeProvider.UtcNow;

        foreach (var entry in ChangeTracker.Entries())
        {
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
