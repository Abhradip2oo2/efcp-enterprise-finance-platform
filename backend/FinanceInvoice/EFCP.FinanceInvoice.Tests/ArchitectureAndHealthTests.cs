using System.Net;
using FluentAssertions;

namespace EFCP.FinanceInvoice.Tests;

public class ArchitectureAndHealthTests : IClassFixture<FinanceWebAppFactory>
{
    private readonly FinanceWebAppFactory _factory;

    public ArchitectureAndHealthTests(FinanceWebAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Domain_Should_Not_Reference_Infrastructure_Or_Identity()
    {
        var domainAssembly = typeof(EFCP.FinanceInvoice.Domain.DomainAssemblyMarker).Assembly;
        var referencedNames = domainAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        referencedNames.Should().NotContain(n => n != null && n.Contains("Infrastructure"));
        referencedNames.Should().NotContain(n => n != null && n.Contains("IdentityCompliance"));
    }

    [Fact]
    public async Task Health_Live_Endpoint_Should_Return_Ok()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
