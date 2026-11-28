using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EFCP.FinanceInvoice.Application.Common.Models;
using EFCP.FinanceInvoice.Application.Common.Security;
using EFCP.FinanceInvoice.Application.Features.Approvals;
using EFCP.FinanceInvoice.Application.Features.Invoices;
using EFCP.FinanceInvoice.Application.Features.Vendors;
using FluentAssertions;

namespace EFCP.FinanceInvoice.Tests;

public class ApprovalWorkflowIntegrationTests : IClassFixture<FinanceWebAppFactory>
{
    private readonly FinanceWebAppFactory _factory;

    public ApprovalWorkflowIntegrationTests(FinanceWebAppFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClientFor(Guid tenantId, Guid userId, params string[] roles)
    {
        var perms = new List<string>
        {
            PermissionCodes.VendorsCreate, PermissionCodes.VendorsRead, PermissionCodes.VendorsVerify,
            PermissionCodes.InvoicesCreate, PermissionCodes.InvoicesRead, PermissionCodes.InvoicesSubmit,
            PermissionCodes.InvoicesApprove
        };
        if (roles.Contains("OrganizationAdmin"))
            perms.Add(PermissionCodes.TenantSettingsManage);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _factory.MintJwt(tenantId, userId, roles, perms));
        return client;
    }

    [Fact]
    public async Task MultiLevel_Threshold_Workflow_Should_Route_And_Approve_Sequentially()
    {
        var tenantId = Guid.NewGuid();
        var admin = CreateClientFor(tenantId, Guid.NewGuid(), "OrganizationAdmin");
        var deptMgr = CreateClientFor(tenantId, Guid.NewGuid(), "DepartmentManager");
        var finMgr = CreateClientFor(tenantId, Guid.NewGuid(), "FinanceManager");

        // Configure 3-tier workflow: <=50k DeptMgr; >50k..200k DeptMgr + FinanceMgr; >500k + OrgAdmin
        var wfRes = await admin.PostAsJsonAsync("/api/v1/approval-workflows", new SaveApprovalWorkflowRequest(
            "Enterprise Tiered Policy",
            IsDefault: true,
            IsActive: true,
            [
                new ApprovalRuleInput(1, 0m, null, null, "DepartmentManager", 24),
                new ApprovalRuleInput(2, 50000.01m, null, null, "FinanceManager", 48),
                new ApprovalRuleInput(3, 500000.01m, null, null, "OrganizationAdmin", 72)
            ]));
        wfRes.StatusCode.Should().Be(HttpStatusCode.Created);

        // Register & verify vendor
        var vRes = await admin.PostAsJsonAsync("/api/v1/vendors", new RegisterVendorRequest(
            "Workflow Vendor", "27AAACW1111A1Z5", "AAACW1111A", "27", "wf@v.com", null, null, null));
        var vendor = (await vRes.Content.ReadFromJsonAsync<VendorDto>())!;
        await admin.PatchAsJsonAsync($"/api/v1/vendors/{vendor.Id}/verify", new VerifyVendorRequest(true, "Verified"));

        // Create invoice totaling ₹2,36,000 (hits tiers 1 & 2: DeptMgr -> FinanceMgr)
        var invRes = await admin.PostAsJsonAsync("/api/v1/invoices", new CreateInvoiceRequest(
            vendor.Id, null, "INV-WF-200", new DateOnly(2026, 11, 28), new DateOnly(2026, 12, 20), null,
            [new InvoiceLineItemInput("Consulting Retainer", "998311", 1m, 200000m, 0m, 18m)]));
        var invoice = (await invRes.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;

        var submitRes = await admin.PostAsync($"/api/v1/invoices/{invoice.Id}/submit", null);
        submitRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var steps = (await submitRes.Content.ReadFromJsonAsync<IReadOnlyList<ApprovalStepDto>>())!;
        steps.Should().HaveCount(2);
        steps[0].Status.Should().Be("Active");
        steps[1].Status.Should().Be("Pending");

        // FinanceManager cannot approve step 1 (DepartmentManager)
        (await finMgr.PostAsJsonAsync($"/api/v1/approvals/steps/{steps[0].StepId}/approve", new ApprovalActionRequest("Premature")))
            .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // DeptMgr sees step 1 in inbox and approves -> activates step 2
        var deptInbox = await deptMgr.GetFromJsonAsync<PagedResult<ApprovalStepDto>>("/api/v1/approvals/inbox");
        deptInbox!.Items.Should().Contain(s => s.StepId == steps[0].StepId);
        (await deptMgr.PostAsJsonAsync($"/api/v1/approvals/steps/{steps[0].StepId}/approve", new ApprovalActionRequest("L1 OK")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        // FinanceMgr sees step 2 in inbox and approves -> Invoice Approved
        var finInbox = await finMgr.GetFromJsonAsync<PagedResult<ApprovalStepDto>>("/api/v1/approvals/inbox");
        finInbox!.Items.Should().Contain(s => s.StepId == steps[1].StepId);
        (await finMgr.PostAsJsonAsync($"/api/v1/approvals/steps/{steps[1].StepId}/approve", new ApprovalActionRequest("L2 OK")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var finalInv = await admin.GetFromJsonAsync<InvoiceDetailDto>($"/api/v1/invoices/{invoice.Id}");
        finalInv!.Status.Should().Be("Approved");

        var history = await admin.GetFromJsonAsync<PagedResult<ApprovalHistoryItemDto>>($"/api/v1/approvals/history?invoiceId={invoice.Id}");
        history!.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task RequestChanges_And_Delegation_Should_Work_Correctly()
    {
        var tenantId = Guid.NewGuid();
        var admin = CreateClientFor(tenantId, Guid.NewGuid(), "OrganizationAdmin");
        var deptMgrId = Guid.NewGuid();
        var delegateUserId = Guid.NewGuid();
        var deptMgr = CreateClientFor(tenantId, deptMgrId, "DepartmentManager");
        var delegateClient = CreateClientFor(tenantId, delegateUserId, "Employee");

        await admin.PostAsJsonAsync("/api/v1/approval-workflows", new SaveApprovalWorkflowRequest(
            "Simple Policy", true, true, [new ApprovalRuleInput(1, 0m, null, null, "DepartmentManager", 24)]));

        var vRes = await admin.PostAsJsonAsync("/api/v1/vendors", new RegisterVendorRequest(
            "Delegate Vendor", "27AAACD1111A1Z5", "AAACD1111A", "27", "d@v.com", null, null, null));
        var vendor = (await vRes.Content.ReadFromJsonAsync<VendorDto>())!;
        await admin.PatchAsJsonAsync($"/api/v1/vendors/{vendor.Id}/verify", new VerifyVendorRequest(true, null));

        var invRes = await admin.PostAsJsonAsync("/api/v1/invoices", new CreateInvoiceRequest(
            vendor.Id, null, "INV-DEL-1", new DateOnly(2026, 11, 28), new DateOnly(2026, 12, 15), null,
            [new InvoiceLineItemInput("Hardware", null, 1m, 10000m, 0m, 18m)]));
        var invoice = (await invRes.Content.ReadFromJsonAsync<InvoiceDetailDto>())!;

        var submitRes = await admin.PostAsync($"/api/v1/invoices/{invoice.Id}/submit", null);
        var steps = (await submitRes.Content.ReadFromJsonAsync<IReadOnlyList<ApprovalStepDto>>())!;

        // Delegate to Employee user, who then requests changes
        (await deptMgr.PostAsJsonAsync($"/api/v1/approvals/steps/{steps[0].StepId}/delegate",
            new DelegateApprovalRequest(delegateUserId, "Out of office")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await delegateClient.PostAsJsonAsync($"/api/v1/approvals/steps/{steps[0].StepId}/request-changes",
            new ApprovalActionRequest("Add serial numbers")))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var afterChanges = await admin.GetFromJsonAsync<InvoiceDetailDto>($"/api/v1/invoices/{invoice.Id}");
        afterChanges!.Status.Should().Be("ChangesRequested");
    }
}
