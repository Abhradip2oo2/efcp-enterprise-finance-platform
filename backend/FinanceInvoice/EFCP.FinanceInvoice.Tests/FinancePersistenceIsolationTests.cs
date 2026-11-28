using EFCP.FinanceInvoice.Application.Common.Interfaces;
using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Infrastructure.MultiTenancy;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using EFCP.FinanceInvoice.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace EFCP.FinanceInvoice.Tests;

public class FinancePersistenceIsolationTests
{
    private static FinanceDbContext CreateInMemoryContext(string dbName, ITenantContext tenantContext)
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new FinanceDbContext(options, tenantContext, new SystemDateTimeProvider());
    }

    [Fact]
    public async Task QueryFilter_Should_Isolate_Vendors_And_Fail_Closed_Without_Tenant()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var ctxA = new TenantContext();
        ctxA.SetTenant(tenantA);
        await using (var db = CreateInMemoryContext(dbName, ctxA))
        {
            db.Vendors.Add(new Vendor(tenantA, "Alpha Supplies", "27AAACA1234A1Z5", "AAACA1234A", "27", "v1@alpha.com"));
            await db.SaveChangesAsync();
        }

        var ctxB = new TenantContext();
        ctxB.SetTenant(tenantB);
        await using (var db = CreateInMemoryContext(dbName, ctxB))
        {
            db.Vendors.Add(new Vendor(tenantB, "Beta Logistics", "29AAACB5678B1Z2", "AAACB5678B", "29", "v1@beta.com"));
            await db.SaveChangesAsync();
        }

        await using (var readA = CreateInMemoryContext(dbName, ctxA))
        {
            var vendorsA = await readA.Vendors.ToListAsync();
            vendorsA.Should().ContainSingle(v => v.LegalName == "Alpha Supplies");
        }

        await using (var readEmpty = CreateInMemoryContext(dbName, new TenantContext()))
        {
            (await readEmpty.Vendors.ToListAsync()).Should().BeEmpty();
        }
    }

    [Fact]
    public async Task SaveChanges_Should_Block_CrossTenant_Vendor_Write()
    {
        var dbName = Guid.NewGuid().ToString("N");
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var ctxA = new TenantContext();
        ctxA.SetTenant(tenantA);
        await using var db = CreateInMemoryContext(dbName, ctxA);

        db.Vendors.Add(new Vendor(tenantB, "Foreign Vendor", "29AAACB5678B1Z2", "AAACB5678B", "29", "v@b.com"));
        var act = () => db.SaveChangesAsync();

        await act.Should().ThrowAsync<DomainException>()
            .Where(e => e.Code == "tenant.cross_tenant_write_blocked");
    }
}
