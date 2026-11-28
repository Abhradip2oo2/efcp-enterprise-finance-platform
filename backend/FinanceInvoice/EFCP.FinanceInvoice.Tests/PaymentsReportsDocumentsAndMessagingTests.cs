using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EFCP.Contracts.Common;
using EFCP.Contracts.Events.Identity;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Approvals;
using EFCP.FinanceInvoice.Application.Features.Documents;
using EFCP.FinanceInvoice.Application.Features.Invoices;
using EFCP.FinanceInvoice.Application.Features.Payments;
using EFCP.FinanceInvoice.Application.Features.Reports;
using EFCP.FinanceInvoice.Application.Features.Vendors;
using EFCP.FinanceInvoice.Infrastructure.Messaging;
using EFCP.FinanceInvoice.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EFCP.FinanceInvoice.Tests;

public class PaymentsReportsDocumentsAndMessagingTests : IClassFixture<FinanceWebAppFactory>
{
    private readonly FinanceWebAppFactory _factory;

    public PaymentsReportsDocumentsAndMessagingTests(FinanceWebAppFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateFullFinanceClient(Guid tenantId, Guid userId)
    {
        var perms = new[]
        {
            PermissionCodes.TenantSettingsManage,
            PermissionCodes.VendorsCreate, PermissionCodes.VendorsRead, PermissionCodes.VendorsVerify,
            PermissionCodes.InvoicesCreate, PermissionCodes.InvoicesRead, PermissionCodes.InvoicesSubmit, PermissionCodes.InvoicesApprove,
            PermissionCodes.PaymentsRecord, PermissionCodes.ReportsRead, PermissionCodes.ReportsExport,
            PermissionCodes.DocumentsUpload, PermissionCodes.DocumentsRead
        };
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _factory.MintJwt(tenantId, userId, ["OrganizationAdmin", "FinanceManager"], perms));
        return client;
    }

    [Fact]
    public async Task Payments_Documents_Reports_And_Exports_Should_Work_EndToEnd()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var client = CreateFullFinanceClient(tenantId, userId);

        // Register & verify vendor + create & auto-approve invoice (no rules configured)
        var vRes = await client.PostAsJsonAsync("/api/v1/vendors", new RegisterVendorRequest(
            "Pay Vendor", "27AAACP1111A1Z5", "AAACP1111A", "27", "p@v.com", null, null, null));
        var vendor = (await vRes.Content.ReadFromJsonAsync<VendorDto>())!;
        await client.PatchAsJsonAsync($"/api/v1/vendors/{vendor.Id}/verify", new VerifyVendorRequest(true, null));

        var invRes = await client.PostAsJsonAsync("/api/v1/invoices", new CreateInvoiceRequest(
            vendor.Id, null, "INV-PAY-1", new DateOnly(2026, 11, 28), new DateOnly(2026, 12, 28), null,
            [new InvoiceLineItemInput("Audit Retainer", "998311", 1m, 10000m, 0m, 18m)]));
        var invoice = (await invRes.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;
        await client.PostAsync($"/api/v1/invoices/{invoice.Id}/submit", null);

        // Upload & download PDF document
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(invoice.Id.ToString()), "invoiceId");
        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4 dummy invoice");
        var fileContent = new ByteArrayContent(pdfBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(fileContent, "file", "invoice-copy.pdf");

        var uploadRes = await client.PostAsync("/api/v1/documents", form);
        uploadRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var docDto = (await uploadRes.Content.ReadFromJsonAsync<DocumentDto>())!;

        var dlRes = await client.GetAsync($"/api/v1/documents/{docDto.Id}/download");
        dlRes.StatusCode.Should().Be(HttpStatusCode.OK);
        (await dlRes.Content.ReadAsByteArrayAsync()).Should().Equal(pdfBytes);

        // Partial payment -> PaymentPending, Overpayment -> 422, Final payment -> Paid
        var part1 = await client.PostAsJsonAsync($"/api/v1/invoices/{invoice.Id}/payments",
            new RecordPaymentRequest(5000m, "NEFT", "UTR-1001", null));
        part1.StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.GetFromJsonAsync<InvoiceDetailDto>($"/api/v1/invoices/{invoice.Id}"))!.Status.Should().Be("PaymentPending");

        (await client.PostAsJsonAsync($"/api/v1/invoices/{invoice.Id}/payments",
            new RecordPaymentRequest(9000m, "NEFT", "UTR-OVER", null))).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var part2 = await client.PostAsJsonAsync($"/api/v1/invoices/{invoice.Id}/payments",
            new RecordPaymentRequest(6800m, "RTGS", "UTR-1002", null));
        part2.StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.GetFromJsonAsync<InvoiceDetailDto>($"/api/v1/invoices/{invoice.Id}"))!.Status.Should().Be("Paid");

        // Summary + GST + Excel & PDF exports
        var summary = await client.GetFromJsonAsync<FinancialSummaryReportDto>("/api/v1/reports/summary");
        summary!.PaidInvoices.Should().Be(1);
        summary.TotalPaidSpend.Should().Be(11800.00m);

        var gst = await client.GetFromJsonAsync<IReadOnlyList<GstSummaryDto>>("/api/v1/reports/gst");
        gst!.Should().HaveCount(2);

        var xlsxRes = await client.GetAsync("/api/v1/reports/export?format=xlsx");
        xlsxRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var xlsxBytes = await xlsxRes.Content.ReadAsByteArrayAsync();
        xlsxBytes[..2].Should().Equal([(byte)'P', (byte)'K']);

        var pdfRes = await client.GetAsync("/api/v1/reports/export?format=pdf");
        pdfRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var exportedPdf = await pdfRes.Content.ReadAsByteArrayAsync();
        Encoding.ASCII.GetString(exportedPdf, 0, 4).Should().Be("%PDF");
    }

    [Fact]
    public async Task IdentityEventProcessor_Should_Sync_Entitlement_And_Department_Idempotently()
    {
        var tenantId = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        var jsonOpts = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var tenantEv = JsonSerializer.Serialize(new IntegrationEventEnvelope<TenantCreatedV1>(
            Guid.NewGuid(), IdentityEventTypes.TenantCreatedV1, DateTime.UtcNow, tenantId, null, "c1", 1,
            new TenantCreatedV1(tenantId, "Sync Org", "sync-org", "29", "INR", "PRO", 500, true)), jsonOpts);

        var deptEv = JsonSerializer.Serialize(new IntegrationEventEnvelope<DepartmentUpdatedV1>(
            Guid.NewGuid(), IdentityEventTypes.DepartmentUpdatedV1, DateTime.UtcNow, tenantId, null, "c2", 1,
            new DepartmentUpdatedV1(deptId, tenantId, "Finance Ops", "FIN", Guid.NewGuid(), true)), jsonOpts);

        using var scope = _factory.Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<IIdentityEventProcessor>();
        await processor.ProcessAsync(IdentityEventTypes.TenantCreatedV1, tenantEv, CancellationToken.None);
        await processor.ProcessAsync(IdentityEventTypes.TenantCreatedV1, tenantEv, CancellationToken.None); // idempotent replay
        await processor.ProcessAsync(IdentityEventTypes.DepartmentUpdatedV1, deptEv, CancellationToken.None);

        var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
        var ent = await db.TenantEntitlementSnapshots.FirstOrDefaultAsync(t => t.TenantId == tenantId);
        ent.Should().NotBeNull();
        ent!.PlanCode.Should().Be("PRO");

        var dept = await db.DepartmentSnapshots.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == deptId);
        dept.Should().NotBeNull();
        dept!.Name.Should().Be("Finance Ops");
    }
}
