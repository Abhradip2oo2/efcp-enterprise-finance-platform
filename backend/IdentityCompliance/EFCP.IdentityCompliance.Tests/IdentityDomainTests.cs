using EFCP.IdentityCompliance.Domain.Common;
using EFCP.IdentityCompliance.Domain.Entities;
using EFCP.IdentityCompliance.Domain.Enums;
using FluentAssertions;

namespace EFCP.IdentityCompliance.Tests;

public class IdentityDomainTests
{
    [Fact]
    public void Tenant_Creation_Should_Normalize_Slug_And_GstStateCode()
    {
        var tenant = new Tenant("Acme Corp", "  ACME-Corp ", "mh", "inr", 4);

        tenant.Slug.Should().Be("acme-corp");
        tenant.GstStateCode.Should().Be("MH");
        tenant.Currency.Should().Be("INR");
        tenant.Status.Should().Be(TenantStatus.Active);
    }

    [Fact]
    public void Tenant_Deactivated_Cannot_Transition_To_Suspended()
    {
        var tenant = new Tenant("Acme Corp", "acme", "27");
        tenant.ChangeStatus(TenantStatus.Deactivated);

        var act = () => tenant.ChangeStatus(TenantStatus.Suspended);

        act.Should().Throw<DomainException>().Which.Code.Should().Be("tenant.invalid_transition");
    }

    [Fact]
    public void RefreshToken_Revoke_Should_Mark_Inactive_And_Record_Replacement()
    {
        var now = DateTime.UtcNow;
        var token = new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), "hash-1", now.AddDays(7));

        token.IsActive(now).Should().BeTrue();
        token.Revoke(now.AddMinutes(5), "hash-2");

        token.IsActive(now.AddMinutes(6)).Should().BeFalse();
        token.ReplacedByTokenHash.Should().Be("hash-2");
    }
}
