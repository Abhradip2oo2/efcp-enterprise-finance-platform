using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Invoices;
using EFCP.FinanceInvoice.Application.Features.Vendors;
using FluentAssertions;

namespace EFCP.FinanceInvoice.Tests;

public class VendorAndInvoiceIntegrationTests : IClassFixture<FinanceWebAppFactory>
{
    private readonly FinanceWebAppFactory _factory;

    public VendorAndInvoiceIntegrationTests(FinanceWebAppFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateAuthorizedClient(Guid tenantId, Guid userId, string[] roles, string[] permissions)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _factory.MintJwt(tenantId, userId, roles, permissions));
        return client;
    }

    [Fact]
    public async Task Vendor_Invoice_Gst_Idempotency_And_Duplicate_Guard_Should_Work()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateAuthorizedClient(
            tenantId,
            userId,
            ["FinanceManager"],
            [
                PermissionCodes.VendorsCreate,
                PermissionCodes.VendorsRead,
                PermissionCodes.VendorsVerify,
                PermissionCodes.InvoicesCreate,
                PermissionCodes.InvoicesRead
            ]);

        // 1. Register Vendor (Inter-state: 29 vs default buyer 27)
        var regVendor = new RegisterVendorRequest(
            "TechCloud India Pvt Ltd",
            "29AAACT1234A1Z5",
            "AAACT1234A",
            "29",
            "billing@techcloud.in",
            "+91-9800000000",
            "XXXX1234",
            "HDFC0000123");

        var vendorRes = await client.PostAsJsonAsync("/api/v1/vendors", regVendor);
        vendorRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var vendor = (await vendorRes.Content.ReadFromJsonAsync<VendorDto>())!;

        // Duplicate GSTIN within same tenant -> 409 Conflict
        (await client.PostAsJsonAsync("/api/v1/vendors", regVendor)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Verify vendor
        var verifyRes = await client.PatchAsJsonAsync($"/api/v1/vendors/{vendor.Id}/verify", new VerifyVendorRequest(true, "GSTIN verified"));
        verifyRes.StatusCode.Should().Be(HttpStatusCode.OK);
        (await verifyRes.Content.ReadFromJsonAsync<VendorDto>())!.VerificationStatus.Should().Be("Verified");

        // 2. Create Draft Invoice with Idempotency-Key
        var createInvoice = new CreateInvoiceRequest(
            vendor.Id,
            null,
            "INV-TC-1001",
            new DateOnly(2026, 11, 28),
            new DateOnly(2026, 12, 28),
            "Annual Cloud Hosting",
            [new InvoiceLineItemInput("Cloud Cluster", "998315", 2m, 10000m, 0m, 18m)]);

        using var req1 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/invoices") { Content = JsonContent.Create(createInvoice) };
        req1.Headers.Add("Idempotency-Key", "idem-key-1001");
        var invRes1 = await client.SendAsync(req1);
        invRes1.StatusCode.Should().Be(HttpStatusCode.Created);
        var invoice1 = (await invRes1.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;
        invoice1.SubTotal.Should().Be(20000.00m);
        invoice1.TotalTax.Should().Be(3600.00m);
        invoice1.GrandTotal.Should().Be(23600.00m);
        invoice1.Taxes.Should().ContainSingle(t => t.TaxType == "IGST" && t.TaxAmount == 3600.00m);

        // Replay with same Idempotency-Key returns same invoice ID
        using var req2 = new HttpRequestMessage(HttpMethod.Post, "/api/v1/invoices") { Content = JsonContent.Create(createInvoice) };
        req2.Headers.Add("Idempotency-Key", "idem-key-1001");
        var invRes2 = await client.SendAsync(req2);
        invRes2.StatusCode.Should().Be(HttpStatusCode.Created);
        invRes2.Headers.Contains("X-Idempotency-Replayed").Should().BeTrue();
        var invoice2 = (await invRes2.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;
        invoice2.Id.Should().Be(invoice1.Id);

        // New request without Idempotency-Key for same Vendor + InvoiceNumber -> 409 Conflict
        (await client.PostAsJsonAsync("/api/v1/invoices", createInvoice)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Update draft & cancel
        var updateRes = await client.PutAsJsonAsync($"/api/v1/invoices/{invoice1.Id}", new UpdateInvoiceRequest(
            null,
            "INV-TC-1001",
            new DateOnly(2026, 11, 28),
            new DateOnly(2026, 12, 30),
            "Updated due date",
            [new InvoiceLineItemInput("Cloud Cluster", "998315", 3m, 10000m, 0m, 18m)]));
        updateRes.StatusCode.Should().Be(HttpStatusCode.OK);
        (await updateRes.Content.ReadFromJsonAsync<InvoiceDetailDto>())!.GrandTotal.Should().Be(35400.00m);

        (await client.PostAsync($"/api/v1/invoices/{invoice1.Id}/cancel", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetFromJsonAsync<InvoiceDetailDto>($"/api/v1/invoices/{invoice1.Id}"))!.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task CrossTenant_Isolation_And_Rbac_Should_Enforce_404_And_403()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var clientA = CreateAuthorizedClient(
            tenantA, Guid.NewGuid(), ["FinanceManager"],
            [PermissionCodes.VendorsCreate, PermissionCodes.VendorsRead, PermissionCodes.InvoicesCreate, PermissionCodes.InvoicesRead]);

        var vRes = await clientA.PostAsJsonAsync("/api/v1/vendors", new RegisterVendorRequest(
            "Alpha Vendor", "27AAAAA0000A1Z5", "AAAAA0000A", "27", "a@v.com", null, null, null));
        vRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var vendorA = (await vRes.Content.ReadFromJsonAsync<VendorDto>())!;

        var invRes = await clientA.PostAsJsonAsync("/api/v1/invoices", new CreateInvoiceRequest(
            vendorA.Id, null, "INV-A-1", new DateOnly(2026, 11, 28), new DateOnly(2026, 12, 10), null,
            [new InvoiceLineItemInput("Item 1", null, 1m, 1000m, 0m, 18m)]));
        invRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var invoiceA = (await invRes.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;

        // Tenant B cannot see or mutate Tenant A's vendor or invoice
        var clientB = CreateAuthorizedClient(
            tenantB, Guid.NewGuid(), ["FinanceManager"],
            [PermissionCodes.VendorsRead, PermissionCodes.VendorsVerify, PermissionCodes.InvoicesRead]);

        (await clientB.GetAsync($"/api/v1/vendors/{vendorA.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await clientB.GetAsync($"/api/v1/invoices/{invoiceA.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var listB = await clientB.GetFromJsonAsync<PagedResult<InvoiceSummaryDto>>("/api/v1/invoices");
        listB!.Items.Should().NotContain(i => i.Id == invoiceA.Id);

        // Employee without vendors.verify gets 403 Forbidden
        var employeeA = CreateAuthorizedClient(
            tenantA, Guid.NewGuid(), ["Employee"], [PermissionCodes.VendorsRead]);
        (await employeeA.PatchAsJsonAsync($"/api/v1/vendors/{vendorA.Id}/verify", new VerifyVendorRequest(true, null)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
