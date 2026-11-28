using EFCP.IdentityCompliance.Application.Common.Interfaces;
using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Entities;
using EFCP.IdentityCompliance.Infrastructure.MultiTenancy;
using EFCP.IdentityCompliance.Infrastructure.Persistence;
using EFCP.IdentityCompliance.Infrastructure.Persistence.Seed;
using EFCP.IdentityCompliance.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace EFCP.IdentityCompliance.Tests;

public class IdentityPersistenceIsolationTests
{
    private static IdentityDbContext CreateInMemoryContext(string dbName, ITenantContext tenantContext)
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new IdentityDbContext(options, tenantContext, new SystemDateTimeProvider());
    }

    [Fact]
    public async Task QueryFilter_Should_Strictly_Isolate_Users_And_Departments_By_Tenant()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var tenantA = new Tenant("Alpha Ltd", "alpha", "27");
        var tenantB = new Tenant("Beta Ltd", "beta", "29");

        var ctx = new TenantContext();
        await using (var setupDb = CreateInMemoryContext(dbName, ctx))
        {
            setupDb.Tenants.AddRange(tenantA, tenantB);
            await setupDb.SaveChangesAsync();

            ctx.SetTenant(tenantA.Id);
            setupDb.Departments.Add(new Department(tenantA.Id, "Finance A", "FIN-A"));
            setupDb.Users.Add(new User(tenantA.Id, "alice@alpha.com", "Alice", "hash"));
            await setupDb.SaveChangesAsync();

            ctx.SetTenant(tenantB.Id);
            setupDb.Departments.Add(new Department(tenantB.Id, "Finance B", "FIN-B"));
            setupDb.Users.Add(new User(tenantB.Id, "bob@beta.com", "Bob", "hash"));
            await setupDb.SaveChangesAsync();
        }

        // Tenant A sees only Tenant A records
        var tenantAContext = new TenantContext();
        tenantAContext.SetTenant(tenantA.Id);
        await using (var dbA = CreateInMemoryContext(dbName, tenantAContext))
        {
            var users = await dbA.Users.ToListAsync();
            var depts = await dbA.Departments.ToListAsync();

            users.Should().ContainSingle(u => u.Email == "alice@alpha.com");
            depts.Should().ContainSingle(d => d.Code == "FIN-A");
        }

        // Fail-closed: no TenantContext yields zero tenant records
        var emptyContext = new TenantContext();
        await using (var dbEmpty = CreateInMemoryContext(dbName, emptyContext))
        {
            (await dbEmpty.Users.ToListAsync()).Should().BeEmpty();
            (await dbEmpty.Departments.ToListAsync()).Should().BeEmpty();
        }
    }

    [Fact]
    public async Task SaveChanges_Should_Block_CrossTenant_Writes_And_AuditLog_Mutations()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        var tenantAContext = new TenantContext();
        tenantAContext.SetTenant(tenantAId);

        await using var db = CreateInMemoryContext(dbName, tenantAContext);

        // Cross-tenant write attempt
        db.Users.Add(new User(tenantBId, "intruder@beta.com", "Intruder", "hash"));
        var crossTenantWrite = () => db.SaveChangesAsync();
        await crossTenantWrite.Should().ThrowAsync<DomainException>()
            .Where(e => e.Code == "tenant.cross_tenant_write_blocked");

        db.ChangeTracker.Clear();

        // Append-only AuditLog protection
        var audit = new AuditLog(tenantAId, Guid.NewGuid(), "Identity", "UserCreated", "User", "123", null, "{}", "corr-1", DateTime.UtcNow);
        db.AuditLogs.Add(audit);
        await db.SaveChangesAsync();

        db.AuditLogs.Remove(audit);
        var deleteAudit = () => db.SaveChangesAsync();
        await deleteAudit.Should().ThrowAsync<DomainException>()
            .Where(e => e.Code == "audit.immutable");
    }

    [Fact]
    public async Task SeedCatalogAsync_Should_Be_Idempotent()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var db = CreateInMemoryContext(dbName, new TenantContext());

        await IdentitySeedData.SeedCatalogAsync(db);
        await IdentitySeedData.SeedCatalogAsync(db);

        (await db.Permissions.CountAsync()).Should().Be(21);
        (await db.SubscriptionPlans.CountAsync()).Should().Be(3);
    }
}
