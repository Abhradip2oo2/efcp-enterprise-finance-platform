using EFCP.FinanceInvoice.Infrastructure.MultiTenancy;
using EFCP.FinanceInvoice.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EFCP.FinanceInvoice.Infrastructure.Persistence;

public sealed class FinanceDesignTimeDbContextFactory : IDesignTimeDbContextFactory<FinanceDbContext>
{
    public FinanceDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FinanceDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=EFCP_FinanceDb;User Id=efcp_finance_user;Password=DevFinance@2026!;TrustServerCertificate=True;Encrypt=False");

        return new FinanceDbContext(optionsBuilder.Options, new TenantContext(), new SystemDateTimeProvider());
    }
}
