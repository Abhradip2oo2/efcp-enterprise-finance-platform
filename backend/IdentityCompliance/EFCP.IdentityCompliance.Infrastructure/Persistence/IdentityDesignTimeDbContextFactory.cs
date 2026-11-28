using EFCP.IdentityCompliance.Infrastructure.MultiTenancy;
using EFCP.IdentityCompliance.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EFCP.IdentityCompliance.Infrastructure.Persistence;

/// <summary>
/// Enables EF Core CLI tooling (dotnet ef migrations add/script) without running the API host.
/// </summary>
public sealed class IdentityDesignTimeDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<IdentityDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=EFCP_IdentityDb;User Id=efcp_identity_user;Password=DevIdentity@2026!;TrustServerCertificate=True;Encrypt=False");

        return new IdentityDbContext(optionsBuilder.Options, new TenantContext(), new SystemDateTimeProvider());
    }
}
