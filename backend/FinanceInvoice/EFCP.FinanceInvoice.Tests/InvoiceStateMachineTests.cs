using EFCP.FinanceInvoice.Domain.Common;
using EFCP.FinanceInvoice.Domain.Entities;
using EFCP.FinanceInvoice.Domain.Enums;
using FluentAssertions;

namespace EFCP.FinanceInvoice.Tests;

public class InvoiceStateMachineTests
{
    private static Invoice CreateDraftWithItem()
    {
        var invoice = new Invoice(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "INV-2026-001",
            new DateOnly(2026, 11, 28),
            new DateOnly(2026, 12, 28));

        invoice.RecalculateAndReplaceItems(
            "27",
            "27",
            [new InvoiceItemSpec("Cloud Audit Services", "998314", 1m, 50000m, 0m, 18m)]);

        return invoice;
    }

    [Fact]
    public void Valid_Lifecycle_From_Draft_To_Paid_Should_Succeed()
    {
        var invoice = CreateDraftWithItem();
        invoice.Status.Should().Be(InvoiceStatus.Draft);
        invoice.GrandTotal.Should().Be(59000.00m);

        invoice.Submit(Guid.NewGuid(), DateTime.UtcNow);
        invoice.Status.Should().Be(InvoiceStatus.Submitted);

        invoice.MoveToPendingApproval();
        invoice.Status.Should().Be(InvoiceStatus.PendingApproval);

        invoice.MarkApproved();
        invoice.Status.Should().Be(InvoiceStatus.Approved);

        invoice.MarkPaymentPending();
        invoice.Status.Should().Be(InvoiceStatus.PaymentPending);

        invoice.MarkPaid();
        invoice.Status.Should().Be(InvoiceStatus.Paid);
    }

    [Fact]
    public void Draft_Cannot_Jump_Directly_To_Paid_Or_Approved()
    {
        var invoice = CreateDraftWithItem();

        var markPaid = () => invoice.MarkPaid();
        markPaid.Should().Throw<DomainException>().Which.Code.Should().Be("invoice.invalid_transition");

        var markApproved = () => invoice.MarkApproved();
        markApproved.Should().Throw<DomainException>().Which.Code.Should().Be("invoice.invalid_transition");
    }

    [Fact]
    public void ChangesRequested_Can_Be_Updated_Back_To_Draft_And_Resubmitted()
    {
        var invoice = CreateDraftWithItem();
        invoice.Submit(Guid.NewGuid(), DateTime.UtcNow);
        invoice.MoveToPendingApproval();
        invoice.RequestChanges("Please attach PO number.");
        invoice.Status.Should().Be(InvoiceStatus.ChangesRequested);

        invoice.UpdateDraftDetails(invoice.DepartmentId, "INV-2026-001", invoice.InvoiceDate, invoice.DueDate, "PO-991 attached");
        invoice.Status.Should().Be(InvoiceStatus.Draft);

        invoice.Submit(Guid.NewGuid(), DateTime.UtcNow);
        invoice.Status.Should().Be(InvoiceStatus.Submitted);
    }
}
